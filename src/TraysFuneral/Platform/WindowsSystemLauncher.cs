using System.ComponentModel;
using System.Diagnostics;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="ISystemLauncher"/>: opens the tools that come with Windows through their documented addresses
/// (ms-settings:, ms-screenclip:) or programs, rather than copying what they do.
/// </summary>
public sealed class WindowsSystemLauncher : ISystemLauncher
{
    /// <summary>Snipping Tool's capture bar, as its documentation describes, with no redirect (an unpackaged app may not get one).</summary>
    private const string ScreenClip = "ms-screenclip://capture/image?rectangle&enabledModes=SnippingAllModes&user-agent=TraysFuneral";

    private const int Windows11Build = 22000;
    private static readonly TimeSpan FocusDelay = TimeSpan.FromMilliseconds(250);

    /// <inheritdoc />
    public bool Launch(SystemTool tool) => tool switch
    {
        SystemTool.VolumeMixer => Environment.OSVersion.Version.Build >= Windows11Build
            ? Open("ms-settings:apps-volume") || Open("sndvol.exe")
            : Open("sndvol.exe"),
        SystemTool.Screenshot => Open(ScreenClip) || Open("ms-screenclip:"),
        SystemTool.ClipboardHistory => PressWindowsV(),
        SystemTool.TaskManager => Open("taskmgr.exe"),
        SystemTool.TaskbarSettings => Open("ms-settings:taskbar"),
        SystemTool.LogFolder => Open(AppLog.EnsureFolder()),
        _ => false,
    };

    /// <summary>
    /// Windows has no address for clipboard history, only Windows+V. The flyout has closed by now; the short wait lets
    /// focus return to the app the user was in, so a pasted item goes there.
    /// </summary>
    private static bool PressWindowsV()
    {
        Thread.Sleep(FocusDelay);
        return NativeMethods.PressWithWindowsKey(0x56);
    }

    private static bool Open(string target)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            Debug.WriteLine($"Could not open {target}: {ex.Message}");
            return false;
        }
    }
}
