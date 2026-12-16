using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// The settings Windows keeps for the notification area's icons: per icon on Windows 11
/// (HKCU\Control Panel\NotifyIconSettings), and the single "always show all icons" value on Windows 10
/// (EnableAutoTray). Methods block and may throw <see cref="UnauthorizedAccessException"/> or <see cref="IOException"/>.
/// </summary>
public interface INotifyIconStore
{
    /// <summary>Gets whether Windows keeps a setting per icon (Windows 11). When false, only EnableAutoTray applies.</summary>
    bool HasPerIconSettings { get; }

    /// <summary>Raised, on any thread, when Windows adds or changes an icon's record.</summary>
    event EventHandler? Changed;

    /// <summary>Reads every per-icon record. Empty on Windows 10.</summary>
    IReadOnlyList<NotifyIconRecord> ReadIcons();

    /// <summary>Sets a record's IsPromoted value, or deletes it when <paramref name="value"/> is null.</summary>
    void WritePromoted(string id, int? value);

    /// <summary>Reads EnableAutoTray (Windows 10); null when not set.</summary>
    int? ReadAutoTray();

    /// <summary>Sets EnableAutoTray, or deletes it when <paramref name="value"/> is null, and tells Explorer.</summary>
    void WriteAutoTray(int? value);
}
