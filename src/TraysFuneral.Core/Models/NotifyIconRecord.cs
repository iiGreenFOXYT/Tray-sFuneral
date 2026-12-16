namespace TraysFuneral.Core.Models;

/// <summary>
/// What Windows 11 keeps about one tray icon under HKCU\Control Panel\NotifyIconSettings\&lt;Id&gt;. Windows keeps a
/// record for every icon an app has ever shown, so a record does not mean the icon is there now.
/// </summary>
/// <param name="Id">The subkey name.</param>
/// <param name="ExecutablePath">The program's full path, with known folders already expanded; null when missing.</param>
/// <param name="InitialTooltip">The tooltip the icon had when Windows first saw it.</param>
/// <param name="Uid">The ID the app gave the icon.</param>
/// <param name="Guid">The icon's GUID, for apps that register one.</param>
/// <param name="IsPromoted">1 when the icon is shown on the taskbar, 0 when it is hidden, null when Windows has not decided.</param>
public sealed record NotifyIconRecord(string Id, string? ExecutablePath, string? InitialTooltip, uint Uid, Guid? Guid, int? IsPromoted);

/// <summary>A top-level or message-only window and the process that owns it.</summary>
/// <param name="Handle">The window handle.</param>
/// <param name="Pid">The owning process.</param>
public sealed record ShellWindow(long Handle, int Pid);
