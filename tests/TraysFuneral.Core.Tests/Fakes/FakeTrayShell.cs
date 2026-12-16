using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>Windows and the icons they own, as Shell_NotifyIconGetRect would report them.</summary>
internal sealed class FakeTrayShell : ITrayShell
{
    public List<ShellWindow> Windows { get; } = [];

    public Dictionary<TrayIconRef, ScreenRect> Icons { get; } = [];

    public List<TrayIconRef> Asked { get; } = [];

    /// <summary>Adds a window for <paramref name="pid"/> that owns icon <paramref name="uid"/> at <paramref name="rect"/>.</summary>
    public TrayIconRef AddIcon(long window, int pid, uint uid, ScreenRect rect)
    {
        Windows.Add(new ShellWindow(window, pid));
        var reference = new TrayIconRef(window, uid);
        Icons[reference] = rect;
        return reference;
    }

    public IReadOnlyList<ShellWindow> ListWindows() => [.. Windows];

    public ScreenRect? GetIconRect(TrayIconRef icon)
    {
        Asked.Add(icon);
        return Icons.TryGetValue(icon, out var rect) ? rect : null;
    }
}
