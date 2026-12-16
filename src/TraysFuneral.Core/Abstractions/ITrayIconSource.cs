using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// Reads the notification area's icons through UI Automation: names (live tooltips) and positions. On Windows 11 the
/// icons on the taskbar; on Windows 10 those and the hidden ones. Windows 11 does not say which program owns an icon
/// here; <see cref="ITrayShell"/> and <see cref="INotifyIconStore"/> fill that in.
/// </summary>
public interface ITrayIconSource
{
    /// <summary>Returns the icons found. Never opens the hidden icons flyout.</summary>
    Task<IReadOnlyList<TrayIcon>> ScanAsync(CancellationToken cancellationToken);
}
