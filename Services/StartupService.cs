using Microsoft.Win32;
using TraysFuneral.Models;

namespace TraysFuneral.Services;

/// <summary>
/// Service for managing Windows startup applications.
/// Reads/writes to registry and startup folders.
/// </summary>
public class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string DisabledKey = @"Software\Microsoft\Windows\CurrentVersion\Run_TraysFuneralDisabled";

    /// <summary>
    /// Retrieves all startup entries from registry and startup folders.
    /// </summary>
    /// <returns>List of startup entries with deduplication</returns>
    public List<StartupEntry> GetStartupEntries()
    {
        var entries = new List<StartupEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            entries.AddRange(GetRegistryEntries(Registry.CurrentUser, RunKey, "HKCU Run", true, seen));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error reading HKCU Run key: {ex.Message}");
        }

        try
        {
            entries.AddRange(GetRegistryEntries(Registry.LocalMachine, RunKey, "HKLM Run", true, seen));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error reading HKLM Run key: {ex.Message}");
        }

        try
        {
            entries.AddRange(GetRegistryEntries(Registry.CurrentUser, DisabledKey, "HKCU Disabled", false, seen));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error reading disabled key: {ex.Message}");
        }

        try
        {
            entries.AddRange(GetFolderEntries(
                Environment.GetFolderPath(Environment.SpecialFolder.Startup), "User Startup", true, seen));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error reading user startup folder: {ex.Message}");
        }

        try
        {
            entries.AddRange(GetFolderEntries(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "Common Startup", true, seen));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error reading common startup folder: {ex.Message}");
        }

        return entries;
    }

    /// <summary>
    /// Enables or disables a startup entry.
    /// </summary>
    /// <param name="entry">The startup entry to modify</param>
    /// <param name="enabled">True to enable, false to disable</param>
    /// <returns>True if successful, false otherwise</returns>
    public bool TrySetEnabled(StartupEntry entry, bool enabled)
    {
        try
        {
            if (enabled)
                EnableEntry(entry);
            else
                DisableEntry(entry);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error setting startup entry {entry.Name}: {ex.Message}");
            return false;
        }
    }

    [Obsolete("Use TrySetEnabled instead")]
    public void SetEnabled(StartupEntry entry, bool enabled) => TrySetEnabled(entry, enabled);

    private void EnableEntry(StartupEntry entry)
    {
        if (entry.Source.Contains("Disabled"))
        {
            using var disabledKey = Registry.CurrentUser.OpenSubKey(DisabledKey, true);
            var value = disabledKey?.GetValue(entry.Name) as string;
            disabledKey?.DeleteValue(entry.Name, false);

            if (value is not null)
            {
                using var runKey = Registry.CurrentUser.OpenSubKey(RunKey, true);
                runKey?.SetValue(entry.Name, value);
                return;
            }
        }

        if (entry.Source.Contains("HKLM"))
        {
            using var runKey = Registry.LocalMachine.OpenSubKey(RunKey, true);
            runKey?.SetValue(entry.Name, entry.ExePath);
        }
        else if (entry.Source.Contains("HKCU"))
        {
            using var runKey = Registry.CurrentUser.OpenSubKey(RunKey, true);
            runKey?.SetValue(entry.Name, entry.ExePath);
        }
    }

    private void DisableEntry(StartupEntry entry)
    {
        if (entry.Source.Contains("HKCU") || entry.Source.Contains("HKLM"))
        {
            using var sourceKey = entry.Source.Contains("HKLM")
                ? Registry.LocalMachine.OpenSubKey(RunKey, true)
                : Registry.CurrentUser.OpenSubKey(RunKey, true);

            var value = sourceKey?.GetValue(entry.Name) as string;
            sourceKey?.DeleteValue(entry.Name, false);

            if (value is not null && entry.Source.Contains("HKCU"))
            {
                using var disabledKey = Registry.CurrentUser.CreateSubKey(DisabledKey);
                disabledKey?.SetValue(entry.Name, value);
            }
        }
    }

    private static List<StartupEntry> GetRegistryEntries(
        RegistryKey baseKey, string subKey, string source, bool enabled, HashSet<string> seen)
    {
        var results = new List<StartupEntry>();

        try
        {
            using var key = baseKey.OpenSubKey(subKey);
            if (key is null) return results;

            foreach (var valueName in key.GetValueNames())
            {
                if (!seen.Add(valueName)) continue;

                var value = key.GetValue(valueName) as string;
                if (string.IsNullOrWhiteSpace(value)) continue;

                results.Add(new StartupEntry
                {
                    Name = valueName,
                    ExePath = value,
                    Source = source,
                    IsEnabled = enabled,
                    IsSelected = false,
                    Arguments = null
                });
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            System.Diagnostics.Debug.WriteLine($"Access denied reading {source}: {ex.Message}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error reading registry entries from {source}: {ex.Message}");
        }

        return results;
    }

    private static List<StartupEntry> GetFolderEntries(
        string folderPath, string source, bool enabled, HashSet<string> seen)
    {
        var results = new List<StartupEntry>();

        try
        {
            if (!Directory.Exists(folderPath)) return results;

            foreach (var file in Directory.GetFiles(folderPath, "*.lnk"))
            {
                try
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    if (!seen.Add(name)) continue;

                    results.Add(new StartupEntry
                    {
                        Name = name,
                        ExePath = file,
                        Source = source,
                        IsEnabled = enabled,
                        IsSelected = false,
                        Arguments = null
                    });
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error processing startup file {file}: {ex.Message}");
                }
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            System.Diagnostics.Debug.WriteLine($"Access denied reading {source} folder: {ex.Message}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error reading folder entries from {source}: {ex.Message}");
        }

        return results;
    }
}
