using System.Diagnostics;
using System.Globalization;
using System.Security;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Presentation;
using TraysFuneral.Core.Safety;

namespace TraysFuneral.Core.Services;

/// <summary>
/// <see cref="IStartupService"/> built on <see cref="IStartupStore"/>.
/// Enabling and disabling writes the StartupApproved values that Task Manager and Settings use,
/// so nothing is deleted or moved and every change can be undone from any of the three.
/// Only this user's entries can change; all-users entries and Windows components are read only.
/// </summary>
public sealed class StartupService(IStartupStore store, ProcessGuard guard, ILocalizer text, TimeProvider? time = null)
    : IStartupService
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    /// <inheritdoc />
    public Task<IReadOnlyList<StartupEntry>> LoadAsync(CancellationToken cancellationToken = default)
        => Task.Run<IReadOnlyList<StartupEntry>>(
            () =>
            {
                var entries = new List<StartupEntry>();
                Read(StartupLocation.UserRun, () => AddRunValues(entries, StartupScope.CurrentUser, StartupLocation.UserRun));
                Read(StartupLocation.MachineRun, () => AddRunValues(entries, StartupScope.AllUsers, StartupLocation.MachineRun));
                Read(StartupLocation.LegacyDisabled, () => AddLegacyValues(entries));
                Read(StartupLocation.UserFolder, () => AddShortcuts(entries, StartupScope.CurrentUser, StartupLocation.UserFolder));
                Read(StartupLocation.CommonFolder, () => AddShortcuts(entries, StartupScope.AllUsers, StartupLocation.CommonFolder));
                return entries;
            },
            cancellationToken);

    /// <inheritdoc />
    public Task<bool> SetEnabledAsync(StartupEntry entry, bool enabled, CancellationToken cancellationToken = default)
        => Task.Run(() => SetEnabled(entry, enabled), cancellationToken);

    private bool SetEnabled(StartupEntry entry, bool enabled)
    {
        if (!entry.CanChange)
            return false;

        try
        {
            switch (entry.Location)
            {
                case StartupLocation.UserRun:
                    store.WriteApproval(ApprovalList.Run, entry.ValueName, Encode(enabled));
                    return true;
                case StartupLocation.UserFolder:
                    store.WriteApproval(ApprovalList.StartupFolder, entry.ValueName, Encode(enabled));
                    return true;
                case StartupLocation.LegacyDisabled when enabled:
                    if (!store.RestoreLegacyValue(entry.ValueName))
                        return false;
                    store.WriteApproval(ApprovalList.Run, entry.ValueName, Encode(true));
                    return true;
                default:
                    return false;
            }
        }
        catch (Exception ex) when (IsAccessError(ex))
        {
            Debug.WriteLine($"Could not change startup entry {entry.Name}: {ex.Message}");
            return false;
        }
    }

    private void AddRunValues(List<StartupEntry> entries, StartupScope scope, StartupLocation location)
    {
        foreach (var value in store.ReadRunValues(scope))
        {
            var isProtected = guard.IsProtectedStartupTarget(value.Command);
            var approval = store.ReadApproval(scope, ApprovalList.Run, value.Name);
            var disabledAt = StartupApproval.DisabledAt(approval);
            entries.Add(new StartupEntry
            {
                Name = value.Name,
                ValueName = value.Name,
                Command = value.Command,
                Location = location,
                CanChange = !isProtected && location == StartupLocation.UserRun,
                Note = NoteFor(location, isProtected),
                FilePath = ProgramPath(value.Command),
                DisabledAt = disabledAt,
                DisabledOn = ShortDate(disabledAt),
                IsEnabled = StartupApproval.IsEnabled(approval),
            });
        }
    }

    private void AddLegacyValues(List<StartupEntry> entries)
    {
        foreach (var value in store.ReadLegacyDisabledValues())
        {
            var isProtected = guard.IsProtectedStartupTarget(value.Command);
            entries.Add(new StartupEntry
            {
                Name = value.Name,
                ValueName = value.Name,
                Command = value.Command,
                Location = StartupLocation.LegacyDisabled,
                CanChange = !isProtected,
                Note = NoteFor(StartupLocation.LegacyDisabled, isProtected),
                FilePath = ProgramPath(value.Command),
                IsEnabled = false,
            });
        }
    }

    private void AddShortcuts(List<StartupEntry> entries, StartupScope scope, StartupLocation location)
    {
        foreach (var shortcut in store.ReadShortcuts(scope))
        {
            var name = Path.GetFileNameWithoutExtension(shortcut.FileName);
            var isProtected = ExclusionList.IsProtectedProcess(name);
            var approval = store.ReadApproval(scope, ApprovalList.StartupFolder, shortcut.FileName);
            var disabledAt = StartupApproval.DisabledAt(approval);
            entries.Add(new StartupEntry
            {
                Name = name,
                ValueName = shortcut.FileName,
                Command = shortcut.FullPath,
                Location = location,
                CanChange = !isProtected && location == StartupLocation.UserFolder,
                Note = NoteFor(location, isProtected),
                FilePath = WindowsPath.IsFullPath(shortcut.FullPath) ? shortcut.FullPath : null,
                DisabledAt = disabledAt,
                DisabledOn = ShortDate(disabledAt),
                IsEnabled = StartupApproval.IsEnabled(approval),
            });
        }
    }

    private string NoteFor(StartupLocation location, bool isProtected) => text.Get(isProtected
        ? "LocationProtected"
        : location switch
        {
            StartupLocation.UserRun => "LocationUserRun",
            StartupLocation.MachineRun => "LocationMachineRun",
            StartupLocation.UserFolder => "LocationUserFolder",
            StartupLocation.CommonFolder => "LocationCommonFolder",
            _ => "LocationLegacy",
        });

    /// <summary>A UTC time as a short local date in the user's regional format, or an empty string.</summary>
    internal static string ShortDate(DateTime? utc)
        => utc is { } value ? value.ToLocalTime().ToString("d", CultureInfo.CurrentCulture) : "";

    /// <summary>The program a startup command runs, with environment variables expanded, when it is a full path.</summary>
    private static string? ProgramPath(string command)
    {
        var exe = StartupCommand.GetExecutable(Environment.ExpandEnvironmentVariables(command));
        return WindowsPath.IsFullPath(exe) ? exe : null;
    }

    private byte[] Encode(bool enabled) => StartupApproval.Encode(enabled, _time.GetUtcNow().UtcDateTime);

    /// <summary>Reads one location; a location the user may not read is skipped so the others still show.</summary>
    private static void Read(StartupLocation location, Action read)
    {
        try
        {
            read();
        }
        catch (Exception ex) when (IsAccessError(ex))
        {
            Debug.WriteLine($"Could not read {location}: {ex.Message}");
        }
    }

    private static bool IsAccessError(Exception ex)
        => ex is UnauthorizedAccessException or SecurityException or IOException;
}
