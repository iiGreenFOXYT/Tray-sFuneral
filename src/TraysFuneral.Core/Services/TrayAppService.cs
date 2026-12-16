using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Safety;

namespace TraysFuneral.Core.Services;

/// <summary>
/// <see cref="ITrayAppService"/> built on the notification area, the process list and <see cref="ProcessGuard"/>.
/// </summary>
public sealed class TrayAppService(ITrayIconSource icons, IProcessHost processes, ProcessGuard guard) : ITrayAppService
{
    /// <summary>Tooltips at or above this length are status text, not a name.</summary>
    private const int MaxTooltipNameLength = 100;

    /// <summary>How long to wait for an ended process to exit.</summary>
    internal static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(5);

    /// <inheritdoc />
    public async Task<IReadOnlyList<TrayApp>> ScanAsync(CancellationToken cancellationToken = default)
    {
        var found = await icons.ScanAsync(cancellationToken).ConfigureAwait(false);
        return await Task.Run(() => ToApps(found), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<bool> EndAsync(TrayApp app, CancellationToken cancellationToken = default)
        => Task.Run(
            async () =>
            {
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
                if (string.IsNullOrWhiteSpace(app.ExePath))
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
        if (string.IsNullOrWhiteSpace(app.ExePath) || !await EndAsync(app, cancellationToken).ConfigureAwait(false))
            return RestartResult.NotEnded;

        return await StartAsync(app, cancellationToken).ConfigureAwait(false)
            ? RestartResult.Restarted
            : RestartResult.NotStarted;
    }

    private List<TrayApp> ToApps(IReadOnlyList<TrayIcon> found)
    {
        var seen = new HashSet<int>();
        var apps = new List<TrayApp>();

        foreach (var icon in found)
        {
            if (icon.Pid <= 0 || !seen.Add(icon.Pid))
                continue;

            // Windows components (explorer owns many tray buttons), services, other users'
            // processes and this app are never listed, so they can never be ended.
            var process = processes.TryGetProcess(icon.Pid);
            if (process is not { ExePath: { } exePath } || !guard.CanTouch(process))
                continue;

            var name = NameFor(icon, process, exePath);
            if (ExclusionList.ShouldHide(name) || ExclusionList.ShouldHide(process.Name))
                continue;

            apps.Add(new TrayApp
            {
                Pid = process.Pid,
                StartTime = process.StartTime,
                ProcessName = process.Name,
                Name = name,
                ExePath = exePath,
                Tooltip = icon.Tooltip,
                IsRunning = true,
                MemoryBytes = process.MemoryBytes,
            });
        }

        return apps;
    }

    private string NameFor(TrayIcon icon, ProcessSnapshot process, string exePath)
    {
        if (!string.IsNullOrWhiteSpace(icon.Tooltip) && icon.Tooltip.Length < MaxTooltipNameLength)
            return icon.Tooltip;

        return processes.GetFileDescription(exePath) ?? process.Name;
    }

    private static bool IsSameProcess(ProcessSnapshot current, TrayApp app)
    {
        if (!string.Equals(current.Name, app.ProcessName, StringComparison.OrdinalIgnoreCase))
            return false;

        return app.StartTime is not { } expected || current.StartTime is not { } actual || actual == expected;
    }
}
