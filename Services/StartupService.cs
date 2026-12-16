using System.Diagnostics;
using System.Security;
using Microsoft.Win32;
using TraysFuneral.Helpers;
using TraysFuneral.Models;

namespace TraysFuneral.Services;

/// <summary>
/// Lists and switches Windows startup entries.
/// Enabling and disabling uses the StartupApproved values that Task Manager and Settings use,
/// so nothing is deleted or moved and every change can be undone from any of the three.
/// Only this user's entries can be changed; all-users entries and Windows components are read only.
/// </summary>
public class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string LegacyDisabledKey = @"Software\Microsoft\Windows\CurrentVersion\Run_TraysFuneralDisabled";
    private const string ApprovedRunKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ApprovedFolderKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";

    /// <summary>
    /// Retrieves all startup entries from the registry and the Startup folders.
    /// </summary>
    public List<StartupEntry> GetStartupEntries()
    {
        var entries = new List<StartupEntry>();
        AddRegistryEntries(entries, Registry.CurrentUser, RunKey, StartupLocation.UserRun);
        AddRegistryEntries(entries, Registry.LocalMachine, RunKey, StartupLocation.MachineRun);
        AddRegistryEntries(entries, Registry.CurrentUser, LegacyDisabledKey, StartupLocation.LegacyDisabled);
        AddFolderEntries(entries, Environment.SpecialFolder.Startup, StartupLocation.UserFolder);
        AddFolderEntries(entries, Environment.SpecialFolder.CommonStartup, StartupLocation.CommonFolder);
        return entries;
    }

    /// <summary>
    /// Enables or disables a startup entry.
    /// </summary>
    /// <returns>True if Windows now has the requested state, false otherwise.</returns>
    public bool TrySetEnabled(StartupEntry entry, bool enabled)
    {
        if (!entry.CanChange)
            return false;

        try
        {
            switch (entry.Location)
            {
                case StartupLocation.UserRun:
                    WriteApproval(ApprovedRunKey, entry.ValueName, enabled);
                    return true;
                case StartupLocation.UserFolder:
                    WriteApproval(ApprovedFolderKey, entry.ValueName, enabled);
                    return true;
                case StartupLocation.LegacyDisabled when enabled:
                    return RestoreLegacy(entry.ValueName);
                default:
                    return false;
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
        {
            Debug.WriteLine($"Error changing startup entry {entry.Name}: {ex.Message}");
            return false;
        }
    }

    private static void WriteApproval(string keyPath, string valueName, bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(keyPath, writable: true);
        key.SetValue(valueName, StartupApproval.Encode(enabled, DateTime.UtcNow), RegistryValueKind.Binary);
    }

    private static bool RestoreLegacy(string valueName)
    {
        using var legacy = Registry.CurrentUser.OpenSubKey(LegacyDisabledKey, writable: true);
        if (legacy?.GetValue(valueName) is not string command)
            return false;

        using (var run = Registry.CurrentUser.CreateSubKey(RunKey, writable: true))
            run.SetValue(valueName, command);
        WriteApproval(ApprovedRunKey, valueName, enabled: true);
        legacy.DeleteValue(valueName, throwOnMissingValue: false);
        return true;
    }

    private static void AddRegistryEntries(List<StartupEntry> entries, RegistryKey root, string subKey, StartupLocation location)
    {
        try
        {
            using var key = root.OpenSubKey(subKey);
            if (key is null) return;

            using var approved = location == StartupLocation.LegacyDisabled ? null : root.OpenSubKey(ApprovedRunKey);

            foreach (var valueName in key.GetValueNames())
            {
                if (key.GetValue(valueName) is not string command || string.IsNullOrWhiteSpace(command))
                    continue;

                var isProtected = ProcessSafety.IsProtectedStartupTarget(command);
                entries.Add(new StartupEntry
                {
                    Name = valueName,
                    ValueName = valueName,
                    Command = command,
                    Location = location,
                    CanChange = !isProtected && location is StartupLocation.UserRun or StartupLocation.LegacyDisabled,
                    Note = NoteFor(location, isProtected),
                    IsEnabled = location != StartupLocation.LegacyDisabled
                                && StartupApproval.IsEnabled(approved?.GetValue(valueName) as byte[]),
                });
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
        {
            Debug.WriteLine($"Error reading {location}: {ex.Message}");
        }
    }

    private static void AddFolderEntries(List<StartupEntry> entries, Environment.SpecialFolder folder, StartupLocation location)
    {
        try
        {
            var path = Environment.GetFolderPath(folder);
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;

            var root = location == StartupLocation.UserFolder ? Registry.CurrentUser : Registry.LocalMachine;
            using var approved = root.OpenSubKey(ApprovedFolderKey);

            foreach (var file in Directory.GetFiles(path, "*.lnk"))
            {
                var fileName = Path.GetFileName(file);
                var name = Path.GetFileNameWithoutExtension(file);
                var isProtected = ExclusionList.IsProtectedProcess(name);
                entries.Add(new StartupEntry
                {
                    Name = name,
                    ValueName = fileName,
                    Command = file,
                    Location = location,
                    CanChange = !isProtected && location == StartupLocation.UserFolder,
                    Note = NoteFor(location, isProtected),
                    IsEnabled = StartupApproval.IsEnabled(approved?.GetValue(fileName) as byte[]),
                });
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException)
        {
            Debug.WriteLine($"Error reading {location}: {ex.Message}");
        }
    }

    private static string NoteFor(StartupLocation location, bool isProtected) => Strings.Get(isProtected
        ? "LocationProtected"
        : location switch
        {
            StartupLocation.UserRun => "LocationUserRun",
            StartupLocation.MachineRun => "LocationMachineRun",
            StartupLocation.UserFolder => "LocationUserFolder",
            StartupLocation.CommonFolder => "LocationCommonFolder",
            _ => "LocationLegacy",
        });
}
