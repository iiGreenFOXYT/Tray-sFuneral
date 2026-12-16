using System.ComponentModel;
using System.Diagnostics;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="IProcessHost"/> on top of <see cref="Process"/>. Every <see cref="Process"/> it opens is disposed before it returns.
/// </summary>
public sealed class WindowsProcessHost : IProcessHost
{
    /// <inheritdoc />
    public IReadOnlyList<ProcessSnapshot> ListProcesses()
    {
        var processes = Process.GetProcesses();
        var snapshots = new List<ProcessSnapshot>(processes.Length);
        using var current = Process.GetCurrentProcess();
        var session = current.SessionId;
        foreach (var process in processes)
        {
            using (process)
            {
                try
                {
                    // Other sessions (services, other users) are never touched, so their paths are not read.
                    var processSession = TryGetSessionId(process);
                    snapshots.Add(processSession == session
                        ? Snapshot(process)
                        : new ProcessSnapshot(process.Id, process.ProcessName, processSession, null, null));
                }
                catch (InvalidOperationException)
                {
                    // Exited while we looked.
                }
            }
        }

        return snapshots;
    }

    /// <inheritdoc />
    public ProcessSnapshot? TryGetProcess(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return Snapshot(process);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return null; // No such process, or it exited while we looked.
        }
    }

    /// <inheritdoc />
    public async Task<bool> KillAsync(ProcessSnapshot target, TimeSpan timeout, CancellationToken cancellationToken)
    {
        Process process;
        try
        {
            process = Process.GetProcessById(target.Pid);
        }
        catch (ArgumentException)
        {
            return true;
        }

        using (process)
        {
            try
            {
                if (target.StartTime is { } expected && TryGetStartTime(process) is { } actual && actual != expected)
                    return true; // The process we meant has exited; its ID now belongs to another program.

                process.Kill();
                using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeoutSource.CancelAfter(timeout);
                await process.WaitForExitAsync(timeoutSource.Token).ConfigureAwait(false);
                return true;
            }
            catch (InvalidOperationException)
            {
                return true; // Exited on its own.
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                Debug.WriteLine($"Process {target.Pid} did not exit within {timeout}");
                return false;
            }
            catch (Exception ex) when (ex is Win32Exception or NotSupportedException)
            {
                Debug.WriteLine($"Could not end process {target.Pid}: {ex.Message}");
                return false;
            }
        }
    }

    /// <inheritdoc />
    public ProcessSnapshot? Start(string exePath)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo { FileName = exePath, UseShellExecute = true });
            if (process is null)
                return null;

            // A launcher may hand off to another process and exit at once; it still started.
            return new ProcessSnapshot(process.Id, Path.GetFileNameWithoutExtension(exePath), TryGetSessionId(process), exePath, TryGetStartTime(process));
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            Debug.WriteLine($"Could not start {exePath}: {ex.Message}");
            return null;
        }
    }

    /// <inheritdoc />
    public string? GetFileDescription(string exePath)
    {
        try
        {
            var description = FileVersionInfo.GetVersionInfo(exePath).FileDescription;
            return string.IsNullOrWhiteSpace(description) ? null : description;
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    private static ProcessSnapshot Snapshot(Process process)
        => new(process.Id, process.ProcessName, TryGetSessionId(process), NativeMethods.GetProcessPath(process.Id), TryGetStartTime(process), TryGetMemory(process));

    private static long? TryGetMemory(Process process)
    {
        try
        {
            return process.WorkingSet64;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }

    private static int TryGetSessionId(Process process)
    {
        try
        {
            return process.SessionId;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return -1; // Unknown; the guard refuses it.
        }
    }

    private static DateTime? TryGetStartTime(Process process)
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
}
