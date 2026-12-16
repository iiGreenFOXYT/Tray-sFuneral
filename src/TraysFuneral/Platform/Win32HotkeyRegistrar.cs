using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="IHotkeyRegistrar"/> on RegisterHotKey. WM_HOTKEY arrives at the hidden window that owns the tray icon,
/// which this class subclasses, so <see cref="Pressed"/> is raised on the UI thread. RegisterHotKey fails when another
/// app has registered the same keys, which is the conflict check.
/// </summary>
public sealed class Win32HotkeyRegistrar : IHotkeyRegistrar, IDisposable
{
    private const int HotkeyId = 0x7F01;
    private const nuint SubclassId = 0x7F01;

    private readonly nint _window;
    private readonly NativeMethods.SubclassProc _proc;
    private bool _registered;

    /// <summary>Starts listening on <paramref name="window"/>, which must belong to the UI thread.</summary>
    public Win32HotkeyRegistrar(nint window)
    {
        _window = window;
        _proc = WindowProc; // Kept in a field so the delegate outlives the native subclass.
        NativeMethods.SetWindowSubclass(_window, _proc, SubclassId, 0);
    }

    /// <inheritdoc />
    public event EventHandler? Pressed;

    /// <inheritdoc />
    public bool TryRegister(Hotkey hotkey)
    {
        Unregister();
        if (!hotkey.IsValid)
            return false;

        _registered = NativeMethods.RegisterHotKey(_window, HotkeyId, (uint)hotkey.Modifiers | NativeMethods.ModNoRepeat, (uint)hotkey.VirtualKey);
        return _registered;
    }

    /// <inheritdoc />
    public void Unregister()
    {
        if (_registered)
            NativeMethods.UnregisterHotKey(_window, HotkeyId);
        _registered = false;
    }

    /// <summary>Unregisters the shortcut and removes the subclass.</summary>
    public void Dispose()
    {
        Unregister();
        NativeMethods.RemoveWindowSubclass(_window, _proc, SubclassId);
    }

    private nint WindowProc(nint hWnd, uint msg, nint wParam, nint lParam, nuint id, nuint refData)
    {
        if (msg == NativeMethods.WmHotkey && wParam == HotkeyId)
        {
            Pressed?.Invoke(this, EventArgs.Empty);
            return 0;
        }

        return NativeMethods.DefSubclassProc(hWnd, msg, wParam, lParam);
    }
}
