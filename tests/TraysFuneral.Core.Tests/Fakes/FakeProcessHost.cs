using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>An in-memory process list.</summary>
internal sealed class FakeProcessHost : IProcessHost
{
    public static readonly DateTime Started = new(2026, 1, 1, 9, 0, 0, DateTimeKind.Local);

    private int _nextPid = 5000;

    public Dictionary<int, ProcessSnapshot> Processes { get; } = new();

    public Dictionary<string, string> Descriptions { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<ProcessSnapshot> Killed { get; } = [];

    public List<string> StartedPaths { get; } = [];

    /// <summary>When false, processes refuse to exit.</summary>
    public bool KillSucceeds { get; set; } = true;

    /// <summary>When false, programs fail to start.</summary>
    public bool StartSucceeds { get; set; } = true;

    /// <summary>Adds a process in the user's session (1) running from Program Files.</summary>
    public ProcessSnapshot Add(int pid, string name, int session = 1, string? path = null, long? memory = null)
    {
        var process = new ProcessSnapshot(pid, name, session, path ?? $@"C:\Program Files\{name}\{name}.exe", Started, memory);
        Processes[pid] = process;
        return process;
    }

    public IReadOnlyList<ProcessSnapshot> ListProcesses() => [.. Processes.Values];

    public ProcessSnapshot? TryGetProcess(int pid) => Processes.GetValueOrDefault(pid);

    public Task<bool> KillAsync(ProcessSnapshot target, TimeSpan timeout, CancellationToken cancellationToken)
    {
        Killed.Add(target);
        if (KillSucceeds)
            Processes.Remove(target.Pid);
        return Task.FromResult(KillSucceeds);
    }

    public ProcessSnapshot? Start(string exePath)
    {
        StartedPaths.Add(exePath);
        if (!StartSucceeds)
            return null;

        var name = Path.GetFileNameWithoutExtension(exePath.Replace('\\', '/'));
        var process = new ProcessSnapshot(_nextPid++, name, TestSystem.UserSession, exePath, Started.AddHours(1));
        Processes[process.Pid] = process;
        return process;
    }

    public string? GetFileDescription(string exePath) => Descriptions.GetValueOrDefault(exePath);
}
