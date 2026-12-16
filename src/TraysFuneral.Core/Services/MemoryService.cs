using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Safety;

namespace TraysFuneral.Core.Services;

/// <summary>
/// The apps using the most memory: the signed-in user's processes, added up per program. Windows components, services,
/// other users' processes and this app are left out, as everywhere, so they can never be ended from here.
/// </summary>
public sealed class MemoryService(IProcessHost processes, ProcessGuard guard)
{
    /// <summary>Returns the <paramref name="count"/> programs using the most memory, the largest first.</summary>
    public Task<IReadOnlyList<MemoryGroup>> ReadTopAsync(int count, CancellationToken cancellationToken = default)
        => Task.Run<IReadOnlyList<MemoryGroup>>(
            () => processes.ListProcesses()
                .Where(p => p.ExePath is not null && p.MemoryBytes is not null && guard.CanTouch(p))
                .GroupBy(p => TrayIconResolver.NormalizePath(p.ExePath!), StringComparer.OrdinalIgnoreCase)
                .Select(g => (Path: g.Key, Processes: g.OrderBy(p => p.StartTime ?? DateTime.MaxValue).ToList(), Memory: g.Sum(p => p.MemoryBytes ?? 0)))
                .OrderByDescending(g => g.Memory)
                .Take(count)
                .Select(g => new MemoryGroup
                {
                    Name = processes.GetFileDescription(g.Path) ?? g.Processes[0].Name,
                    ExePath = g.Path,
                    MemoryBytes = g.Memory,
                    Processes = g.Processes,
                })
                .ToList(),
            cancellationToken);

    /// <summary>
    /// Ends every process of <paramref name="group"/>, oldest first, each through <see cref="ProcessGuard"/>. A process
    /// that has already exited, or whose ID now belongs to another program, counts as ended and is left alone.
    /// </summary>
    /// <returns>How many of the group's processes are no longer running.</returns>
    public Task<int> EndAsync(MemoryGroup group, CancellationToken cancellationToken = default)
        => Task.Run(
            async () =>
            {
                var ended = 0;
                foreach (var process in group.Processes)
                {
                    var current = processes.TryGetProcess(process.Pid);
                    if (current is null || !string.Equals(current.Name, process.Name, StringComparison.OrdinalIgnoreCase)
                        || (process.StartTime is { } started && current.StartTime is { } now && started != now))
                    {
                        ended++;
                        continue;
                    }

                    if (guard.CanTouch(current) && await processes.KillAsync(current, TrayAppService.ExitTimeout, cancellationToken).ConfigureAwait(false))
                        ended++;
                }

                return ended;
            },
            cancellationToken);
}
