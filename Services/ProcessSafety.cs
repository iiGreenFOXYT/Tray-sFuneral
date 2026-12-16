using System.ComponentModel;
using System.Diagnostics;
using TraysFuneral.Helpers;

namespace TraysFuneral.Services;

/// <summary>
/// The one gate for every process the app lists, ends or starts again.
/// A process passes only if it belongs to the signed-in user's session, is not this app,
/// is not a Windows component, and does not run from the Windows folder.
/// </summary>
public static class ProcessSafety
{
    private static readonly int CurrentSessionId = Process.GetCurrentProcess().SessionId;
    private static readonly string WindowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    public static bool CanTouch(Process process, out string? exePath)
    {
        exePath = null;

        try
        {
            // 0 is the idle process and 4 is System.
            if (process.Id <= 4 || process.Id == Environment.ProcessId)
                return false;

            // Session 0 holds services; other sessions belong to other users.
            if (process.SessionId == 0 || process.SessionId != CurrentSessionId)
                return false;

            exePath = NativeMethods.GetProcessPath(process.Id);
            return !ExclusionList.IsProtected(process.ProcessName, exePath, WindowsFolder);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            Debug.WriteLine($"Treating process {process.Id} as protected: {ex.Message}");
            return false;
        }
    }

    public static bool IsProtectedStartupTarget(string command)
    {
        var exe = StartupCommand.GetExecutable(Environment.ExpandEnvironmentVariables(command));
        return ExclusionList.IsProtectedStartupTarget(exe, WindowsFolder);
    }
}
