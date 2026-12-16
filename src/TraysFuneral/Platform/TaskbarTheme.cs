using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace TraysFuneral.Platform;

/// <summary>
/// Whether the taskbar is light or dark, and when that changes. The taskbar follows the "Windows mode" setting
/// (SystemUsesLightTheme), not the app mode (AppsUseLightTheme), so a notification area icon must follow the former.
/// Windows broadcasts WM_SETTINGCHANGE with "ImmersiveColorSet" when either changes; this class subclasses the
/// hidden window that owns the tray icon to hear it, so <see cref="Changed"/> is raised on the UI thread.
/// </summary>
public sealed class TaskbarTheme : IDisposable
{
    private const nuint SubclassId = 0x7F02;
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private readonly nint _window;
    private readonly NativeMethods.SubclassProc _proc;

    /// <summary>Starts listening on <paramref name="window"/>, which must belong to the UI thread.</summary>
    public TaskbarTheme(nint window)
    {
        _window = window;
        IsLight = ReadIsLight();
        _proc = WindowProc; // Kept in a field so the delegate outlives the native subclass.
        NativeMethods.SetWindowSubclass(_window, _proc, SubclassId, 0);
    }

    /// <summary>Raised when the taskbar turns light or dark.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets whether the taskbar is light. Dark when the setting is missing, as on Windows 10 before 1903.</summary>
    public bool IsLight { get; private set; }

    /// <summary>Removes the subclass.</summary>
    public void Dispose() => NativeMethods.RemoveWindowSubclass(_window, _proc, SubclassId);

    private static bool ReadIsLight()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue("SystemUsesLightTheme") is int value && value != 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private nint WindowProc(nint hWnd, uint msg, nint wParam, nint lParam, nuint id, nuint refData)
    {
        if (msg == NativeMethods.WmSettingChange && lParam != 0
            && Marshal.PtrToStringUni(lParam) == "ImmersiveColorSet")
        {
            var isLight = ReadIsLight();
            if (isLight != IsLight)
            {
                IsLight = isLight;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }

        return NativeMethods.DefSubclassProc(hWnd, msg, wParam, lParam);
    }
}
