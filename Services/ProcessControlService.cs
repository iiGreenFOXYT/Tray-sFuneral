using System.Diagnostics;

namespace TraysFuneral.Services;

/// <summary>
/// Service for managing process lifecycle operations (kill, start, restart).
/// </summary>
public class ProcessControlService
{
    private const int ProcessExitTimeoutMs = 5000;
    private const int RestartDelayMs = 500;

    /// <summary>
    /// Attempts to terminate a process by its Process ID.
    /// </summary>
    /// <param name="pid">The Process ID to terminate</param>
    /// <returns>True if the process was successfully terminated, false otherwise</returns>
    public bool TryKillProcess(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill();
            var exited = process.WaitForExit(ProcessExitTimeoutMs);
            return exited;
        }
        catch (ArgumentException)
        {
            // Process not found - already terminated
            return true;
        }
        catch (InvalidOperationException)
        {
            // Process already exited
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error killing process {pid}: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Attempts to start a process from the specified executable path.
    /// </summary>
    /// <param name="exePath">Full path to the executable</param>
    /// <returns>True if the process was started successfully, false otherwise</returns>
    public bool TryStartProcess(string exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath))
            return false;

        try
        {
            var info = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = true
            };
            return Process.Start(info) is not null;
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error starting process {exePath}: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Unexpected error starting process {exePath}: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Attempts to restart a process by terminating it and starting it again.
    /// </summary>
    /// <param name="pid">The Process ID to restart</param>
    /// <param name="exePath">Full path to the executable to restart</param>
    /// <returns>True if both kill and start operations succeeded, false otherwise</returns>
    public bool TryRestartProcess(int pid, string exePath)
    {
        if (!TryKillProcess(pid))
            return false;

        System.Threading.Thread.Sleep(RestartDelayMs);
        return TryStartProcess(exePath);
    }

    // Legacy methods for backward compatibility
    [Obsolete("Use TryKillProcess instead")]
    public void KillProcess(int pid) => TryKillProcess(pid);

    [Obsolete("Use TryStartProcess instead")]
    public void StartProcess(string exePath) => TryStartProcess(exePath);

    [Obsolete("Use TryRestartProcess instead")]
    public void RestartProcess(int pid, string exePath) => TryRestartProcess(pid, exePath);
}
