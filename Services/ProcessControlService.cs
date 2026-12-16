using System.ComponentModel;
using System.Diagnostics;
using TraysFuneral.Models;

namespace TraysFuneral.Services;

/// <summary>
/// Ends and starts tray applications. Every action goes through <see cref="ProcessSafety"/> first.
/// </summary>
public class ProcessControlService
{
    private const int ProcessExitTimeoutMs = 5000;

    /// <summary>
    /// Ends the process behind <paramref name="app"/>.
    /// </summary>
    /// <returns>True if the app is no longer running, false if it is protected or would not end.</returns>
    public async Task<bool> TryKillAsync(TrayApp app)
    {
        Process process;
        try
        {
            process = Process.GetProcessById(app.Pid);
        }
        catch (ArgumentException)
        {
            return true; // Already gone.
        }

        using (process)
        {
            try
            {
                if (!IsSameProcess(process, app))
                    return true; // The app we listed has exited and Windows gave its PID to another program.

                if (!ProcessSafety.CanTouch(process, out _))
                {
                    Debug.WriteLine($"Refusing to end protected process {app.ProcessName} ({app.Pid})");
                    return false;
                }

                process.Kill();
                using var timeout = new CancellationTokenSource(ProcessExitTimeoutMs);
                await process.WaitForExitAsync(timeout.Token);
                return true;
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine($"Process {app.Pid} did not exit in time");
                return false;
            }
            catch (InvalidOperationException)
            {
                return true; // Exited while we were looking at it.
            }
            catch (Exception ex) when (ex is Win32Exception or NotSupportedException)
            {
                Debug.WriteLine($"Error ending process {app.Pid}: {ex.Message}");
                return false;
            }
        }
    }

    /// <summary>
    /// Starts <paramref name="app"/> again from its executable and records the new PID.
    /// </summary>
    public bool TryStart(TrayApp app)
    {
        if (string.IsNullOrWhiteSpace(app.ExePath))
            return false;

        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = app.ExePath,
                UseShellExecute = true
            });
            if (process is null)
                return false;

            app.Pid = process.Id;
            app.StartTime = TryGetStartTime(process);
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            Debug.WriteLine($"Error starting {app.ExePath}: {ex.Message}");
            return false;
        }
    }

    public static DateTime? TryGetStartTime(Process process)
    {
        try
        {
            return process.StartTime;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }

    private static bool IsSameProcess(Process process, TrayApp app)
    {
        if (!string.Equals(process.ProcessName, app.ProcessName, StringComparison.OrdinalIgnoreCase))
            return false;

        if (app.StartTime is not { } expected)
            return true;

        return TryGetStartTime(process) is not { } actual || actual == expected;
    }
}
