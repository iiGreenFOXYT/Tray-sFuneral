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

    /// <summary>Gets the icon's tooltip, which is also how the app finds the icon again to click it.</summary>
    public string? Tooltip { get; init; }

    /// <summary>Gets how Windows identifies the icon, when known. Used to click the app's own icon.</summary>
    public TrayIconRef? IconRef { get; init; }

    /// <summary>Gets whether the app has an icon in the notification area now. False for a pinned app that is not there.</summary>
    public bool HasIcon { get; init; } = true;

    /// <summary>
    /// Gets whether the app knows which program owns the icon, so it can end, start or restart it.
    /// False for an icon whose program could not be identified: it can still be clicked.
    /// </summary>
    public bool CanControl { get; init; } = true;

    /// <summary>Gets or sets whether the app is pinned to the top of the list.</summary>
    [ObservableProperty]
    public partial bool IsPinned { get; set; }

    /// <summary>Gets or sets how many processes run from the app's program, as read by the last scan. Zero when stopped.</summary>
    [ObservableProperty]
    public partial int ProcessCount { get; set; }

    /// <summary>Gets or sets whether the app is selected in the list.</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Gets or sets whether the app is running.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(State))]
    [NotifyPropertyChangedFor(nameof(CanEnd))]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    public partial bool IsRunning { get; set; }

    /// <summary>Gets what the row says under the name.</summary>
    public TrayAppState State => !CanControl
        ? TrayAppState.Unidentified
        : IsRunning ? TrayAppState.Running : HasIcon ? TrayAppState.Stopped : TrayAppState.NotInTray;

    /// <summary>Gets whether the row offers End task: the app runs and its program is known.</summary>
    public bool CanEnd => CanControl && IsRunning;

    /// <summary>Gets whether the row offers Start: the app is stopped and its program is known.</summary>
    public bool CanStart => CanControl && !IsRunning && !string.IsNullOrEmpty(ExePath);

    /// <summary>
    /// Gets or sets the working set of every process running from the app's program, added up, in bytes, as read by
    /// the last scan. Null when it could not be read or the app is not running.
    /// </summary>
    [ObservableProperty]
    public partial long? MemoryBytes { get; set; }

    /// <summary>Returns the name, which is also what screen readers announce for the row.</summary>
    public override string ToString() => Name;

    partial void OnIsRunningChanged(bool value)
    {
        // A stopped app uses no memory; a started one is measured again on the next scan.
        if (!value)
        {
            MemoryBytes = null;
            ProcessCount = 0;
        }
    }
}

/// <summary>What a tray app row says under its name.</summary>
public enum TrayAppState
{
    /// <summary>Running, with an icon in the notification area.</summary>
    Running,

    /// <summary>Ended from this app; Start opens it again.</summary>
    Stopped,

    /// <summary>Pinned, with no icon in the notification area now.</summary>
    NotInTray,

    /// <summary>An icon whose program could not be identified. It can be clicked, not ended.</summary>
    Unidentified,
}
