namespace TraysFuneral.Core.ViewModels;

/// <summary>The pages of the flyout.</summary>
public enum ShellPage
{
    /// <summary>The hub: quick tools and the apps in the notification area.</summary>
    Tray,

    /// <summary>Startup apps.</summary>
    Startup,

    /// <summary>The apps using the most memory.</summary>
    Memory,

    /// <summary>Settings: shortcut, show all icons, start with Windows.</summary>
    Settings,
}
