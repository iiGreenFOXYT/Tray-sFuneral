using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="ITrayShell"/> on EnumWindows, message-only windows and Shell_NotifyIconGetRect. All three are public,
/// documented calls; Explorer answers the last one the same way it answers an app asking where its own icon is.
/// </summary>
public sealed class WindowsTrayShell : ITrayShell
{
    /// <inheritdoc />
    public IReadOnlyList<ShellWindow> ListWindows()
        => NativeMethods.ListWindows().Select(w => new ShellWindow(w.Handle, w.Pid)).ToList();

    /// <inheritdoc />
    public ScreenRect? GetIconRect(TrayIconRef icon) => Locate(icon);

    /// <summary>Where the icon is now, in physical pixels, or null when Windows has no such icon.</summary>
    internal ScreenRect? Locate(TrayIconRef icon)
        => NativeMethods.GetNotifyIconRect((nint)icon.Window, icon.Uid, icon.Guid) is { } r
            ? new ScreenRect(r.Left, r.Top, r.Right, r.Bottom)
            : null;
}
