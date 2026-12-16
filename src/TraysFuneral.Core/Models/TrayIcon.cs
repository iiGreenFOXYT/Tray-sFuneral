namespace TraysFuneral.Core.Models;

/// <summary>
/// One icon in the notification area.
/// </summary>
/// <param name="Pid">The process that owns the icon's window, or 0 when unknown.</param>
/// <param name="Tooltip">The icon's accessible name, usually its tooltip.</param>
public sealed record TrayIcon(int Pid, string? Tooltip);
