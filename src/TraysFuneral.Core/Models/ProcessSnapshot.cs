namespace TraysFuneral.Core.Models;

/// <summary>
/// What the app knows about a running process at one moment.
/// </summary>
/// <param name="Pid">Process ID.</param>
/// <param name="Name">Process name without ".exe".</param>
/// <param name="SessionId">Windows session, or -1 when it could not be read.</param>
/// <param name="ExePath">Full path of the program, or null when Windows would not say.</param>
/// <param name="StartTime">When the process started, or null when it could not be read.</param>
/// <param name="MemoryBytes">The process's working set in bytes, or null when it could not be read.</param>
public sealed record ProcessSnapshot(int Pid, string Name, int SessionId, string? ExePath, DateTime? StartTime, long? MemoryBytes = null);
