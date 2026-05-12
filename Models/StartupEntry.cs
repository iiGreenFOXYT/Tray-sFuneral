using CommunityToolkit.Mvvm.ComponentModel;

namespace TraysFuneral.Models;

/// <summary>
/// Represents a Windows startup application entry.
/// Can be from registry or startup folder.
/// </summary>
public partial class StartupEntry : ObservableObject
{
    /// <summary>
    /// Gets the name/key of the startup entry.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets the executable path of the startup application.
    /// </summary>
    public required string ExePath { get; init; }

    /// <summary>
    /// Gets the source location of the startup entry (HKCU Run, HKLM Run, startup folder, etc).
    /// </summary>
    public required string Source { get; init; }

    /// <summary>
    /// Gets optional command-line arguments for the startup application.
    /// </summary>
    public string? Arguments { get; init; }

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
