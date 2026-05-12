using Microsoft.Win32;
using TraysFuneral.Models;

namespace TraysFuneral.Services;

public class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string DisabledKey = @"Software\Microsoft\Windows\CurrentVersion\Run_TraysFuneralDisabled";

    public List<StartupEntry> GetStartupEntries()
    {
        var entries = new List<StartupEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        entries.AddRange(GetRegistryEntries(Registry.CurrentUser, RunKey, "HKCU Run", true, seen));
        entries.AddRange(GetRegistryEntries(Registry.LocalMachine, RunKey, "HKLM Run", true, seen));
        entries.AddRange(GetRegistryEntries(Registry.CurrentUser, DisabledKey, "HKCU Disabled", false, seen));

        entries.AddRange(GetFolderEntries(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup), "User Startup", true, seen));

        entries.AddRange(GetFolderEntries(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "Common Startup", true, seen));

        return entries;
    }

    public void SetEnabled(StartupEntry entry, bool enabled)
    {
        if (enabled)
            EnableEntry(entry);
        else
            DisableEntry(entry);
    }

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
        catch
        {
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
        }
        catch
        {
        }

        return results;
    }
}
