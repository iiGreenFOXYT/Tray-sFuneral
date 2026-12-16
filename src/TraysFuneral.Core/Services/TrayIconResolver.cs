using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Services;

/// <summary>
/// Works out which program owns each notification area icon, without reading Explorer's memory.
/// <list type="number">
/// <item>Windows 11 keeps a record per icon (program path, initial tooltip, icon ID). For each record whose program is
/// running, every window of that program is asked through Shell_NotifyIconGetRect whether it owns an icon with that
/// ID. A yes names the exact process and tells a live icon from a stale record.</item>
/// <item>The names UI Automation reads (live tooltips) replace the recorded tooltips where the positions match.</item>
/// <item>An icon still without a program (Windows 10, or no record) is matched by name to a running program's file
/// description or process name, only when exactly one program matches.</item>
/// </list>
/// Pure logic over the inputs, so it is tested without Windows.
/// </summary>
public static class TrayIconResolver
{
    /// <summary>Names shorter than this never match a program by name; too many programs share them.</summary>
    internal const int MinNameMatchLength = 3;

    /// <summary>
    /// Returns the live icons behind <paramref name="records"/>: one per record whose program runs and has a window that
    /// owns the icon. Each comes with its owner's process ID, its reference and where it is.
    /// </summary>
    public static List<TrayIcon> FromRecords(
        IReadOnlyList<NotifyIconRecord> records,
        IReadOnlyList<ProcessSnapshot> processes,
        IReadOnlyList<ShellWindow> windows,
        ITrayShell shell)
    {
        var byPath = processes
            .Where(p => !string.IsNullOrEmpty(p.ExePath))
            .GroupBy(p => NormalizePath(p.ExePath!), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderBy(p => p.StartTime ?? DateTime.MaxValue).ToList(), StringComparer.OrdinalIgnoreCase);
        var windowsByPid = windows.GroupBy(w => w.Pid).ToDictionary(g => g.Key, g => g.Select(w => w.Handle).ToList());

        var found = new List<TrayIcon>();
        foreach (var record in records)
        {
            if (string.IsNullOrWhiteSpace(record.ExecutablePath) || !byPath.TryGetValue(NormalizePath(record.ExecutablePath), out var owners))
                continue;

            var icon = FindLive(record, owners, windowsByPid, shell);
            if (icon is not null)
                found.Add(icon);
        }

        return found;
    }

    /// <summary>
    /// Puts the two views together: icons from records, named by the UI Automation icon at the same place, then the UI
    /// Automation icons no record explained. Icons on the taskbar come first, in taskbar order; hidden ones follow.
    /// </summary>
    public static List<TrayIcon> Merge(IReadOnlyList<TrayIcon> shown, IReadOnlyList<TrayIcon> fromRecords)
    {
        var used = new HashSet<int>();
        var placed = new List<(int Order, TrayIcon Icon)>();
        var hidden = new List<TrayIcon>();

        foreach (var icon in fromRecords)
        {
            var at = icon.Bounds is { IsEmpty: false } bounds ? IndexAt(shown, bounds, used) : -1;
            if (at < 0)
            {
                hidden.Add(icon with { IsHidden = true });
                continue;
            }

            used.Add(at);
            var liveName = shown[at].Tooltip;
            placed.Add((at, icon with
            {
                Tooltip = string.IsNullOrWhiteSpace(liveName) ? icon.Tooltip : liveName,
                IsHidden = false,
            }));
        }

        for (var i = 0; i < shown.Count; i++)
        {
            if (!used.Contains(i))
                placed.Add((i, shown[i]));
        }

        return [.. placed.OrderBy(p => p.Order).Select(p => p.Icon), .. hidden];
    }

    /// <summary>
    /// Finds the program behind an icon that has none yet: by the path Windows recorded, or by its name. Returns the
    /// oldest process of the one program that matches, or null when none or more than one program matches.
    /// </summary>
    /// <param name="icon">The icon.</param>
    /// <param name="processes">The running processes to choose from.</param>
    /// <param name="describe">Reads a program's file description; called once per program at most.</param>
    public static ProcessSnapshot? FindOwnerByName(TrayIcon icon, IReadOnlyList<ProcessSnapshot> processes, Func<string, string?> describe)
    {
        var withPath = processes.Where(p => !string.IsNullOrEmpty(p.ExePath)).ToList();

        if (!string.IsNullOrWhiteSpace(icon.ExecutablePath))
        {
            var path = NormalizePath(icon.ExecutablePath);
            return Oldest(withPath.Where(p => string.Equals(NormalizePath(p.ExePath!), path, StringComparison.OrdinalIgnoreCase)));
        }

        var name = icon.Tooltip?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length < MinNameMatchLength)
            return null;

        var matches = withPath
            .GroupBy(p => NormalizePath(p.ExePath!), StringComparer.OrdinalIgnoreCase)
            .Where(g => NameMatches(name, g.First().Name) || NameMatches(name, describe(g.First().ExePath!)))
            .ToList();

        return matches.Count == 1 ? Oldest(matches[0]) : null;
    }

    /// <summary>
    /// Whether an icon's name is a program's name, alone or followed by status ("Discord - 3 unread", "Steam: Online").
    /// </summary>
    internal static bool NameMatches(string iconName, string? programName)
    {
        var program = programName?.Trim();
        if (string.IsNullOrEmpty(program) || program.Length < MinNameMatchLength)
            return false;

        if (string.Equals(iconName, program, StringComparison.OrdinalIgnoreCase))
            return true;

        return iconName.Length > program.Length
               && iconName.StartsWith(program, StringComparison.OrdinalIgnoreCase)
               && !char.IsLetterOrDigit(iconName[program.Length]);
    }

    /// <summary>Paths compare without surrounding quotes or a \\?\ prefix, with backslashes.</summary>
    internal static string NormalizePath(string path)
    {
        var p = path.Trim().Trim('"').Replace('/', '\\');
        return p.StartsWith(@"\\?\", StringComparison.Ordinal) ? p[4..] : p;
    }

    private static TrayIcon? FindLive(NotifyIconRecord record, List<ProcessSnapshot> owners, Dictionary<int, List<long>> windowsByPid, ITrayShell shell)
    {
        foreach (var process in owners)
        {
            if (!windowsByPid.TryGetValue(process.Pid, out var handles))
                continue;

            foreach (var handle in handles)
            {
                var reference = new TrayIconRef(handle, record.Uid, record.Guid);
                if (shell.GetIconRect(reference) is { } rect)
                    return new TrayIcon(process.Pid, record.InitialTooltip, reference, record.IsPromoted != 1, record.ExecutablePath, rect);
            }
        }

        // An icon registered by GUID is found without its window; its owner is the program's oldest process.
        if (record.Guid is { } guid && shell.GetIconRect(new TrayIconRef(0, 0, guid)) is { } byGuid)
            return new TrayIcon(owners[0].Pid, record.InitialTooltip, new TrayIconRef(0, 0, guid), record.IsPromoted != 1, record.ExecutablePath, byGuid);

        return null;
    }

    private static int IndexAt(IReadOnlyList<TrayIcon> shown, ScreenRect bounds, HashSet<int> used)
    {
        for (var i = 0; i < shown.Count; i++)
        {
            if (!used.Contains(i) && shown[i].Bounds is { IsEmpty: false } b && bounds.Contains(b.CenterX, b.CenterY))
                return i;
        }

        return -1;
    }

    private static ProcessSnapshot? Oldest(IEnumerable<ProcessSnapshot> processes)
        => processes.OrderBy(p => p.StartTime ?? DateTime.MaxValue).FirstOrDefault();
}
