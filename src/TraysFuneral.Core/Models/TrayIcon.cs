namespace TraysFuneral.Core.Models;

/// <summary>
/// One icon in the notification area.
/// </summary>
/// <param name="Pid">The process that owns the icon, or 0 when unknown.</param>
/// <param name="Tooltip">The icon's name: its live tooltip, or the tooltip Windows recorded when the icon first appeared.</param>
/// <param name="Ref">How Windows identifies the icon (its window and ID), when known. Used to click it.</param>
/// <param name="IsHidden">True when the icon sits in the hidden icons flyout rather than on the taskbar.</param>
/// <param name="ExecutablePath">The program Windows recorded for the icon, when known.</param>
/// <param name="Bounds">Where the icon is on screen, in physical pixels, when known.</param>
public sealed record TrayIcon(
    int Pid,
    string? Tooltip,
    TrayIconRef? Ref = null,
    bool IsHidden = false,
    string? ExecutablePath = null,
    ScreenRect? Bounds = null);

/// <summary>How Shell_NotifyIcon identifies an icon: the window that registered it and its ID, or a GUID.</summary>
/// <param name="Window">The window handle that receives the icon's messages, or 0 when the icon is identified by GUID.</param>
/// <param name="Uid">The ID the app gave the icon.</param>
/// <param name="Guid">The icon's GUID, for apps that register one.</param>
public sealed record TrayIconRef(long Window, uint Uid, Guid? Guid = null);

/// <summary>A rectangle on screen in physical pixels.</summary>
/// <param name="Left">Left edge.</param>
/// <param name="Top">Top edge.</param>
/// <param name="Right">Right edge, exclusive.</param>
/// <param name="Bottom">Bottom edge, exclusive.</param>
public readonly record struct ScreenRect(int Left, int Top, int Right, int Bottom)
{
    /// <summary>Gets whether the rectangle has no area.</summary>
    public bool IsEmpty => Right <= Left || Bottom <= Top;

    /// <summary>Gets the horizontal centre.</summary>
    public int CenterX => Left + ((Right - Left) / 2);

    /// <summary>Gets the vertical centre.</summary>
    public int CenterY => Top + ((Bottom - Top) / 2);

    /// <summary>Returns whether the point is inside the rectangle.</summary>
    public bool Contains(int x, int y) => x >= Left && x < Right && y >= Top && y < Bottom;
}

/// <summary>Which mouse button a click on an app's own tray icon uses.</summary>
public enum TrayClick
{
    /// <summary>A left click: what the app does when you click its icon, usually opening its window.</summary>
    Primary,

    /// <summary>A right click: the app's own menu.</summary>
    Secondary,
}
