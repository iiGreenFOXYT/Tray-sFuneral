using CommunityToolkit.Mvvm.ComponentModel;

namespace TraysFuneral.Core.Models;

/// <summary>
/// An app with an icon in the notification area, as shown in the tray list.
/// </summary>
public sealed partial class TrayApp : ObservableObject
{
    /// <summary>Gets or sets the process ID. Updated when the app is started again from the list.</summary>
    public int Pid { get; set; }

    /// <summary>
    /// Gets or sets when the process started. With <see cref="ProcessName"/> it makes sure
    /// a process ID that Windows has reused for another program is never ended by mistake.
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>Gets the process name without ".exe".</summary>
    public required string ProcessName { get; init; }

    /// <summary>Gets the name shown in the list.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the full path of the program.</summary>
    public required string ExePath { get; init; }

    /// <summary>Gets the icon's tooltip.</summary>
    public string? Tooltip { get; init; }

    /// <summary>Gets or sets whether the app is selected in the list.</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Gets or sets whether the app is running.</summary>
    [ObservableProperty]
    public partial bool IsRunning { get; set; }

    /// <summary>
    /// Gets or sets the working set of the process that owns the icon, in bytes, as read by the last scan.
    /// Null when it could not be read or the app is not running. Helper processes the app starts are not counted.
    /// </summary>
    [ObservableProperty]
    public partial long? MemoryBytes { get; set; }

    /// <summary>Returns the name, which is also what screen readers announce for the row.</summary>
    public override string ToString() => Name;

    partial void OnIsRunningChanged(bool value)
    {
        // A stopped app uses no memory; a started one is measured again on the next scan.
        if (!value)
            MemoryBytes = null;
    }
}
