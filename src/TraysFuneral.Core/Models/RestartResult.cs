namespace TraysFuneral.Core.Models;

/// <summary>What happened when the app tried to restart a tray app.</summary>
public enum RestartResult
{
    /// <summary>The old process ended and the program started again.</summary>
    Restarted,

    /// <summary>The old process could not be ended, so nothing was started. The app is still running.</summary>
    NotEnded,

    /// <summary>The old process ended but the program did not start again. The app is stopped.</summary>
    NotStarted,
}
