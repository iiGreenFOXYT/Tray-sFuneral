using System.Diagnostics;
using System.Globalization;
using Microsoft.Win32;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="INotifyIconStore"/> on HKCU\Control Panel\NotifyIconSettings (Windows 11) and EnableAutoTray
/// (Windows 10). Writes go only to the current user's IsPromoted and EnableAutoTray values. A background thread
/// watches the key and raises <see cref="Changed"/> when Windows adds a record (a new icon), not for every value it
/// writes (Windows updates icon pictures there often).
/// </summary>
public sealed class RegistryNotifyIconStore : INotifyIconStore, IDisposable
{
    private const string SettingsKey = @"Control Panel\NotifyIconSettings";
    private const string ExplorerKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer";
    private const uint NotifyName = 0x1;       // REG_NOTIFY_CHANGE_NAME: subkeys added or removed.

    private readonly ManualResetEvent _stop = new(false);
    private EventHandler? _changed;
    private Thread? _watcher;

    /// <inheritdoc />
    public bool HasPerIconSettings
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(SettingsKey);
            return key is not null;
        }
    }

    /// <inheritdoc />
    public event EventHandler? Changed
    {
        add
        {
            _changed += value;
            StartWatching();
        }
        remove => _changed -= value;
    }

    /// <inheritdoc />
    public IReadOnlyList<NotifyIconRecord> ReadIcons()
    {
        using var root = Registry.CurrentUser.OpenSubKey(SettingsKey);
        if (root is null)
            return [];

        var records = new List<NotifyIconRecord>();
        foreach (var id in root.GetSubKeyNames())
        {
            using var key = root.OpenSubKey(id);
            if (key is null)
                continue;

            records.Add(new NotifyIconRecord(
                id,
                ExpandKnownFolder(key.GetValue("ExecutablePath") as string),
                key.GetValue("InitialTooltip") as string,
                AsUInt(key.GetValue("UID")),
                AsGuid(key.GetValue("IconGuid")),
                key.GetValue("IsPromoted") is int promoted ? promoted : null));
        }

        return records;
    }

    /// <inheritdoc />
    public void WritePromoted(string id, int? value)
    {
        using var key = Registry.CurrentUser.OpenSubKey($@"{SettingsKey}\{id}", writable: true);
        if (key is null)
            return; // Windows removed the record; nothing to put back.

        if (value is { } v)
            key.SetValue("IsPromoted", v, RegistryValueKind.DWord);
        else
            key.DeleteValue("IsPromoted", throwOnMissingValue: false);
    }

    /// <inheritdoc />
    public int? ReadAutoTray()
    {
        using var key = Registry.CurrentUser.OpenSubKey(ExplorerKey);
        return key?.GetValue("EnableAutoTray") is int value ? value : null;
    }

    /// <inheritdoc />
    public void WriteAutoTray(int? value)
    {
        using (var key = Registry.CurrentUser.CreateSubKey(ExplorerKey, writable: true))
        {
            if (value is { } v)
                key.SetValue("EnableAutoTray", v, RegistryValueKind.DWord);
            else
                key.DeleteValue("EnableAutoTray", throwOnMissingValue: false);
        }

        NativeMethods.BroadcastTraySettingsChange();
    }

    /// <summary>Stops the watcher thread.</summary>
    public void Dispose()
    {
        _stop.Set();
        _watcher?.Join(TimeSpan.FromSeconds(2));
        _stop.Dispose();
    }

    /// <summary>
    /// ExecutablePath starts with a known folder's GUID ({6D809377-...}\App\app.exe) for programs in standard folders.
    /// </summary>
    internal static string? ExpandKnownFolder(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || path[0] != '{')
            return path;

        var end = path.IndexOf('}', StringComparison.Ordinal);
        if (end < 0 || !Guid.TryParse(path.AsSpan(0, end + 1), out var folder))
            return path;

        var expanded = NativeMethods.GetKnownFolderPath(folder);
        return expanded is null ? path : expanded + path[(end + 1)..];
    }

    private static uint AsUInt(object? value) => value switch
    {
        int i => unchecked((uint)i),
        long l => unchecked((uint)l),
        string s when uint.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var u) => u,
        _ => 0,
    };

    private static Guid? AsGuid(object? value) => value switch
    {
        byte[] { Length: 16 } bytes => new Guid(bytes) is var g && g != Guid.Empty ? g : null,
        string s when Guid.TryParse(s, out var g) && g != Guid.Empty => g,
        _ => null,
    };

    private void StartWatching()
    {
        if (_watcher is not null)
            return;

        _watcher = new Thread(Watch) { IsBackground = true, Name = "NotifyIconSettings watcher" };
        _watcher.Start();
    }

    private void Watch()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(SettingsKey);
            if (key is null)
                return;

            using var changed = new AutoResetEvent(false);
            while (true)
            {
                if (NativeMethods.RegNotifyChangeKeyValue(key.Handle, true, NotifyName, changed.SafeWaitHandle, true) != 0)
                    return;

                if (WaitHandle.WaitAny([changed, _stop]) == 1)
                    return;

                // Windows writes a new record in several steps; let it finish.
                if (_stop.WaitOne(TimeSpan.FromMilliseconds(500)))
                    return;

                _changed?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ObjectDisposedException)
        {
            Debug.WriteLine($"Stopped watching the notification area settings: {ex.Message}");
        }
    }
}
