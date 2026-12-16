using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// The documented Windows calls that tell which window owns a tray icon. Read only. Implementations block, so callers
/// run them off the UI thread.
/// </summary>
public interface ITrayShell
{
    /// <summary>Lists the top-level and message-only windows and the process of each.</summary>
    IReadOnlyList<ShellWindow> ListWindows();

    /// <summary>
    /// Asks Windows where the icon <paramref name="icon"/> is (Shell_NotifyIconGetRect). Returns null when no such icon
    /// exists now, which is how a live icon is told from a stale NotifyIconSettings record.
    /// </summary>
    ScreenRect? GetIconRect(TrayIconRef icon);
}
