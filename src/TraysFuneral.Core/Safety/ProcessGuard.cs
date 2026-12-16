using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Safety;

/// <summary>
/// The one gate for every process the app lists, ends or starts again, and for every startup entry it changes.
/// A process passes only if it belongs to the signed-in user's session, is not this app,
/// is not a Windows component, and does not run from the Windows folder.
/// </summary>
public sealed class ProcessGuard(SystemContext system)
{
    /// <summary>Process IDs at or below this belong to the idle process (0) and System (4).</summary>
    private const int LastSystemPid = 4;

    /// <summary>Returns whether the app may list, end or restart <paramref name="process"/>.</summary>
    public bool CanTouch(ProcessSnapshot process)
        => process.Pid > LastSystemPid
           && process.Pid != system.CurrentProcessId
           && process.SessionId > 0 // Session 0 holds services.
           && process.SessionId == system.CurrentSessionId
           && !ExclusionList.IsProtected(process.Name, process.ExePath, system.WindowsFolder);

    /// <summary>Returns whether a startup command starts a Windows component, so it must stay read only.</summary>
    public bool IsProtectedStartupTarget(string command)
    {
        var exe = StartupCommand.GetExecutable(Environment.ExpandEnvironmentVariables(command));
        return ExclusionList.IsProtectedStartupTarget(exe, system.WindowsFolder);
    }
}
