using CommunityToolkit.Mvvm.ComponentModel;

namespace TraysFuneral.Models;

/// <summary>
/// Represents a system tray application.
/// </summary>
public partial class TrayApp : ObservableObject
{
    /// <summary>
    /// Gets the Process ID of the tray application.
    /// </summary>
    public int Pid { get; init; }

    /// <summary>
    /// Gets the display name of the tray application.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the executable path of the tray application.
    /// </summary>
    public required string ExePath { get; init; }

    /// <summary>
    /// Gets the tooltip text of the tray icon.
    /// </summary>
    public string? Tooltip { get; init; }

    /// <summary>
    /// Gets or sets whether the application is selected in the UI.
    /// </summary>
    [ObservableProperty]
    private bool _isSelected;

    /// <summary>
    /// Gets or sets whether the application is currently running.
    /// </summary>
    [ObservableProperty]
    private bool _isRunning;

    /// <summary>
    /// Gets whether this application can be killed (must be running).
    /// </summary>
    public bool IsKillable => IsRunning;

    /// <summary>
    /// Gets whether this application can be started (must not be running and have valid path).
    /// </summary>
    public bool IsStartable => !IsRunning && !string.IsNullOrEmpty(ExePath);
}
