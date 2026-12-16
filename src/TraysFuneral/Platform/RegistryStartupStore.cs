using Microsoft.Win32;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="IStartupStore"/> on top of the Windows registry and the Startup folders.
/// Writes go only to HKEY_CURRENT_USER; every key it opens is disposed before it returns.
/// </summary>
public sealed class RegistryStartupStore : IStartupStore
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string LegacyDisabledKey = @"Software\Microsoft\Windows\CurrentVersion\Run_TraysFuneralDisabled";
    private const string ApprovedRunKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ApprovedFolderKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";

    /// <inheritdoc />
    public IReadOnlyList<StartupValue> ReadRunValues(StartupScope scope) => ReadValues(Root(scope), RunKey);

    /// <inheritdoc />
    public IReadOnlyList<StartupValue> ReadLegacyDisabledValues() => ReadValues(Registry.CurrentUser, LegacyDisabledKey);

    /// <inheritdoc />
    public IReadOnlyList<StartupShortcut> ReadShortcuts(StartupScope scope)
    {
        var folder = Environment.GetFolderPath(scope == StartupScope.CurrentUser
            ? Environment.SpecialFolder.Startup
            : Environment.SpecialFolder.CommonStartup);
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            return [];

        return Directory.EnumerateFiles(folder, "*.lnk")
            .Select(path => new StartupShortcut(Path.GetFileName(path), path))
            .ToList();
    }

    /// <inheritdoc />
    public byte[]? ReadApproval(StartupScope scope, ApprovalList list, string name)
    {
        using var key = Root(scope).OpenSubKey(ApprovalKey(list));
        return key?.GetValue(name) as byte[];
    }

    /// <inheritdoc />
    public void WriteApproval(ApprovalList list, string name, byte[] value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(ApprovalKey(list), writable: true);
        key.SetValue(name, value, RegistryValueKind.Binary);
    }

    /// <inheritdoc />
    public bool RestoreLegacyValue(string name)
    {
        using var legacy = Registry.CurrentUser.OpenSubKey(LegacyDisabledKey, writable: true);
        if (legacy?.GetValue(name) is not string command)
            return false;

        using (var run = Registry.CurrentUser.CreateSubKey(RunKey, writable: true))
        {
            run.SetValue(name, command);
        }

        legacy.DeleteValue(name, throwOnMissingValue: false);
        return true;
    }

    private static RegistryKey Root(StartupScope scope)
        => scope == StartupScope.CurrentUser ? Registry.CurrentUser : Registry.LocalMachine;

    private static string ApprovalKey(ApprovalList list)
        => list == ApprovalList.Run ? ApprovedRunKey : ApprovedFolderKey;

    private static List<StartupValue> ReadValues(RegistryKey root, string subKey)
    {
        using var key = root.OpenSubKey(subKey);
        if (key is null)
            return [];

        var values = new List<StartupValue>();
        foreach (var name in key.GetValueNames())
        {
            if (key.GetValue(name) is string command && !string.IsNullOrWhiteSpace(command))
                values.Add(new StartupValue(name, command));
        }

        return values;
    }
}
