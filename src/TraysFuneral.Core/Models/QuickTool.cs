namespace TraysFuneral.Core.Models;

/// <summary>The quick tools in the hub, in the order they show.</summary>
public enum QuickToolId
{
    /// <summary>Switch: show every app's icon on the taskbar.</summary>
    ShowAllIcons,

    /// <summary>Switch: keep the PC from sleeping.</summary>
    KeepAwake,

    /// <summary>Opens the Windows volume mixer (volume per app).</summary>
    VolumeMixer,

    /// <summary>Starts a Snipping Tool capture.</summary>
    Screenshot,

    /// <summary>Opens the Windows clipboard history.</summary>
    ClipboardHistory,

    /// <summary>Opens Task Manager.</summary>
    TaskManager,

    /// <summary>Opens the startup apps page.</summary>
    StartupApps,

    /// <summary>Opens the page of apps using the most memory.</summary>
    Memory,
}

/// <summary>Something in Windows that a quick tool opens.</summary>
public enum SystemTool
{
    /// <summary>Settings, Volume mixer (Windows 11), or the classic mixer (Windows 10).</summary>
    VolumeMixer,

    /// <summary>Snipping Tool's capture bar.</summary>
    Screenshot,

    /// <summary>The clipboard history panel (Windows+V).</summary>
    ClipboardHistory,

    /// <summary>Task Manager.</summary>
    TaskManager,

    /// <summary>Settings, Taskbar, where Windows lists the notification area's icons.</summary>
    TaskbarSettings,

    /// <summary>The folder with the app's own log and crash reports, in File Explorer.</summary>
    LogFolder,
}

/// <summary>Whether Tray's Funeral starts when the user signs in.</summary>
public enum SelfStartupState
{
    /// <summary>It does not start at sign-in.</summary>
    Disabled,

    /// <summary>It starts at sign-in.</summary>
    Enabled,

    /// <summary>Turned off in Task Manager or by policy; only the user can turn it back on there.</summary>
    DisabledByUser,

    /// <summary>This build cannot start at sign-in.</summary>
    Unavailable,
}
