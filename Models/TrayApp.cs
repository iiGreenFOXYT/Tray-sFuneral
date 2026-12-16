using CommunityToolkit.Mvvm.ComponentModel;

namespace TraysFuneral.Models;

/// <summary>
/// Represents a system tray application.
/// </summary>
public partial class TrayApp : ObservableObject
{
    /// <summary>
    /// Gets or sets the Process ID. Updated when the app is started again from the list.
    /// </summary>
    public int Pid { get; set; }

    /// <summary>
    /// Gets or sets when the process started, used with <see cref="ProcessName"/> to make sure
    /// a PID that Windows has reused for another program is never ended by mistake.
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// Gets the process name as Windows reports it, without ".exe".
    /// </summary>
    public required string ProcessName { get; init; }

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
}
