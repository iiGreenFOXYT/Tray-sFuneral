using System.Diagnostics;
using System.Security;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Safety;

namespace TraysFuneral.Core.Services;

/// <summary>
/// <see cref="ITrayAppService"/> built on the notification area, the process list and <see cref="ProcessGuard"/>.
/// <paramref name="shell"/>, <paramref name="iconSettings"/> and <paramref name="invoker"/> are optional: without the
/// first two, owners come only from the icons' windows and from names; without the third, icons cannot be clicked.
/// </summary>
public sealed class TrayAppService(
    ITrayIconSource icons,
    IProcessHost processes,
    ProcessGuard guard,
    ITrayShell? shell = null,
    INotifyIconStore? iconSettings = null,
    ITrayIconInvoker? invoker = null) : ITrayAppService
{
    /// <summary>Tooltips at or above this length are status text, not a name.</summary>
    private const int MaxTooltipNameLength = 100;

    /// <summary>How long to wait for an ended process to exit.</summary>
    internal static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(5);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TrayApp>> ScanAsync(CancellationToken cancellationToken = default)
    {
        var shown = await icons.ScanAsync(cancellationToken).ConfigureAwait(false);
        return await Task.Run(() => ToApps(shown), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<bool> EndAsync(TrayApp app, CancellationToken cancellationToken = default)
        => Task.Run(
            async () =>
            {
                if (!app.CanControl)
                    return false;

                var current = processes.TryGetProcess(app.Pid);
                if (current is null || !IsSameProcess(current, app))
                    return true; // The app has exited; its ID may now belong to another program.

                if (!guard.CanTouch(current))
                    return false;

                return await processes.KillAsync(current, ExitTimeout, cancellationToken).ConfigureAwait(false);
            },
            cancellationToken);

    /// <inheritdoc />
    public Task<bool> StartAsync(TrayApp app, CancellationToken cancellationToken = default)
        => Task.Run(
            () =>
            {
                if (!app.CanControl || string.IsNullOrWhiteSpace(app.ExePath))
                    return false;

                var started = processes.Start(app.ExePath);
                if (started is null)
                    return false;

                app.Pid = started.Pid;
                app.StartTime = started.StartTime;
                return true;
            },
            cancellationToken);

    /// <inheritdoc />
    public async Task<RestartResult> RestartAsync(TrayApp app, CancellationToken cancellationToken = default)
    {
        // Without a program path it could not be started again, so it is not ended either.
        if (!app.CanControl || string.IsNullOrWhiteSpace(app.ExePath) || !await EndAsync(app, cancellationToken).ConfigureAwait(false))
            return RestartResult.NotEnded;

        return await StartAsync(app, cancellationToken).ConfigureAwait(false)
            ? RestartResult.Restarted
            : RestartResult.NotStarted;
    }

    /// <inheritdoc />
    public Task<bool> ClickIconAsync(TrayApp app, TrayClick click, CancellationToken cancellationToken = default)
    {
        if (invoker is null || !app.HasIcon || (app.IconRef is null && string.IsNullOrWhiteSpace(app.Tooltip)))
            return Task.FromResult(false);

        return invoker.ClickAsync(app.IconRef, app.Tooltip, click, cancellationToken);
    }

    private List<TrayApp> ToApps(IReadOnlyList<TrayIcon> shown)
    {
        var all = processes.ListProcesses();
        var found = WithRecords(shown, all);

        // Every process the user may touch, by program, for adding up memory.
        var allowed = all.Where(p => p.ExePath is not null && guard.CanTouch(p)).ToList();
        var byPath = allowed
            .GroupBy(p => TrayIconResolver.NormalizePath(p.ExePath!), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);
        var descriptions = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        string? Describe(string path)
        {
            if (!descriptions.TryGetValue(path, out var description))
                descriptions[path] = description = processes.GetFileDescription(path);
            return description;
        }

        var seenPids = new HashSet<int>();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var apps = new List<TrayApp>();

        foreach (var icon in found)
        {
            var owner = icon.Pid > 0
                ? processes.TryGetProcess(icon.Pid)
                : TrayIconResolver.FindOwnerByName(icon, all, Describe);

            if (owner is null)
            {
                // An icon with no program found can still be clicked. An icon whose process has exited is skipped.
                if (icon.Pid <= 0)
                    AddUnidentified(icon, apps, seenNames);
                continue;
            }

            // Windows components (explorer owns some tray buttons), services, other users' processes and this app
            // are never listed, so they can never be ended.
            if (owner is not { ExePath: { } exePath } || !guard.CanTouch(owner) || !seenPids.Add(owner.Pid))
                continue;

            var name = NameFor(icon, owner, exePath, Describe);
            if (ExclusionList.ShouldHide(name) || ExclusionList.ShouldHide(owner.Name))
                continue;

            var group = byPath.GetValueOrDefault(TrayIconResolver.NormalizePath(exePath)) ?? [owner];
            long? memory = group.Any(p => p.MemoryBytes is not null) ? group.Sum(p => p.MemoryBytes ?? 0) : null;

            apps.Add(new TrayApp
            {
                Pid = owner.Pid,
                StartTime = owner.StartTime,
                ProcessName = owner.Name,
                Name = name,
                ExePath = exePath,
                Tooltip = icon.Tooltip,
                IconRef = icon.Ref,
                IsRunning = true,
                MemoryBytes = memory,
                ProcessCount = group.Count,
            });
        }

        return apps;
    }

    /// <summary>Adds the Windows 11 records' view when the shell can tell which window owns each icon.</summary>
    private List<TrayIcon> WithRecords(IReadOnlyList<TrayIcon> shown, IReadOnlyList<ProcessSnapshot> all)
    {
        if (shell is null || iconSettings is null)
            return [.. shown];

        try
        {
            if (!iconSettings.HasPerIconSettings)
                return [.. shown];

            var records = iconSettings.ReadIcons();
            if (records.Count == 0)
                return [.. shown];

            var fromRecords = TrayIconResolver.FromRecords(records, all, shell.ListWindows(), shell);
            return TrayIconResolver.Merge(shown, fromRecords);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
        {
            Debug.WriteLine($"Could not read the notification area's settings: {ex.Message}");
            return [.. shown];
        }
    }

    private static void AddUnidentified(TrayIcon icon, List<TrayApp> apps, HashSet<string> seenNames)
    {
        var name = icon.Tooltip?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length >= MaxTooltipNameLength || ExclusionList.ShouldHide(name) || !seenNames.Add(name))
            return;

        apps.Add(new TrayApp
        {
            ProcessName = "",
            Name = name,
            ExePath = "",
            Tooltip = icon.Tooltip,
            IconRef = icon.Ref,
            IsRunning = true,
            CanControl = false,
        });
    }

    private static string NameFor(TrayIcon icon, ProcessSnapshot process, string exePath, Func<string, string?> describe)
    {
        if (!string.IsNullOrWhiteSpace(icon.Tooltip) && icon.Tooltip.Length < MaxTooltipNameLength)
            return icon.Tooltip;

        return describe(exePath) ?? process.Name;
    }

    private static bool IsSameProcess(ProcessSnapshot current, TrayApp app)
    {
        if (!string.Equals(current.Name, app.ProcessName, StringComparison.OrdinalIgnoreCase))
            return false;

        return app.StartTime is not { } expected || current.StartTime is not { } actual || actual == expected;
    }
}
