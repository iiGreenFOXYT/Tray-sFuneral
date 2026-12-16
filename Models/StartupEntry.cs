using CommunityToolkit.Mvvm.ComponentModel;

namespace TraysFuneral.Models;

/// <summary>
/// Where Windows reads a startup entry from.
/// </summary>
public enum StartupLocation
{
    /// <summary>HKCU\...\Run: this user's registry entries.</summary>
    UserRun,

    /// <summary>HKLM\...\Run: all users. Read only, needs administrator rights.</summary>
    MachineRun,

    /// <summary>This user's Startup folder.</summary>
    UserFolder,

    /// <summary>The all-users Startup folder. Read only, needs administrator rights.</summary>
    CommonFolder,

    /// <summary>Moved aside by an earlier version of this app; enabling moves it back to HKCU\...\Run.</summary>
    LegacyDisabled,
}

/// <summary>
/// Represents a Windows startup application entry.
/// </summary>
public partial class StartupEntry : ObservableObject
{
    /// <summary>
    /// Gets the name shown in the list.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the registry value name, or the shortcut's file name for Startup folder entries.
    /// </summary>
    public required string ValueName { get; init; }

    /// <summary>
    /// Gets the command line, or the shortcut path for Startup folder entries.
    /// </summary>
    public required string Command { get; init; }

    /// <summary>
    /// Gets where the entry lives.
    /// </summary>
    public required StartupLocation Location { get; init; }

    /// <summary>
    /// Gets whether this app may enable or disable the entry.
    /// False for all-users entries and Windows components.
    /// </summary>
    public bool CanChange { get; init; }

    /// <summary>
    /// Gets the localized line that says where the entry lives, or why it is read only.
    /// </summary>
    public required string Note { get; init; }

    /// <summary>
    /// Gets or sets whether this startup entry is enabled.
    /// </summary>
    [ObservableProperty]
    private bool _isEnabled;

    /// <summary>
    /// Gets or sets whether this startup entry is selected in the UI.
    /// </summary>
    [ObservableProperty]
    private bool _isSelected;
}
