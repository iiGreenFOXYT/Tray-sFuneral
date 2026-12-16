using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// The operating system's processes. Implementations block, so callers run them off the UI thread.
/// </summary>
public interface IProcessHost
{
    /// <summary>Reads every running process the app can see, with its path and memory where Windows allows.</summary>
    IReadOnlyList<ProcessSnapshot> ListProcesses();

    /// <summary>Reads a running process, or returns null when no process has that ID.</summary>
    ProcessSnapshot? TryGetProcess(int pid);

    /// <summary>
    /// Ends exactly the process in <paramref name="target"/> and waits for it to exit.
    /// Does nothing when its ID now belongs to a process that started at a different time.
    /// </summary>
    /// <returns>True when that process is no longer running.</returns>
    Task<bool> KillAsync(ProcessSnapshot target, TimeSpan timeout, CancellationToken cancellationToken);

    /// <summary>Starts a program and returns the new process, or null when it could not start.</summary>
    ProcessSnapshot? Start(string exePath);

    /// <summary>Returns the file description from a program's version information, if it has one.</summary>
    string? GetFileDescription(string exePath);
}
