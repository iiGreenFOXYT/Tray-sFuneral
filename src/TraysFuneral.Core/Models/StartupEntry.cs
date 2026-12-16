using CommunityToolkit.Mvvm.ComponentModel;

namespace TraysFuneral.Core.Models;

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
/// A program that Windows starts when the user signs in, as shown on the startup page.
/// </summary>
public sealed partial class StartupEntry : ObservableObject
{
    /// <summary>Gets the name shown in the list.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the registry value name, or the shortcut's file name for Startup folder entries.</summary>
    public required string ValueName { get; init; }

    /// <summary>Gets the command line, or the shortcut path for Startup folder entries.</summary>
    public required string Command { get; init; }

    /// <summary>Gets where the entry lives.</summary>
    public required StartupLocation Location { get; init; }

    /// <summary>Gets whether this app may enable or disable the entry. False for all-users entries and Windows components.</summary>
    public bool CanChange { get; init; }

    /// <summary>Gets the localized line that says where the entry lives, or why it is read only.</summary>
    public required string Note { get; init; }

    /// <summary>
    /// Gets the file the entry starts: the program for registry entries, the shortcut for Startup folder entries.
    /// Null when the command does not name a full path.
    /// </summary>
    public string? FilePath { get; init; }

    /// <summary>
    /// Gets when the entry was disabled, in UTC, as Windows recorded it in the StartupApproved value.
    /// Null when it is enabled or Windows did not record a time.
    /// </summary>
    public DateTime? DisabledAt { get; init; }

    /// <summary>Gets <see cref="DisabledAt"/> as a short date in the user's regional format, or an empty string.</summary>
    public string DisabledOn { get; init; } = "";

    /// <summary>Gets or sets whether Windows starts this entry.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; }

    /// <summary>Gets or sets whether the entry is selected in the list.</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Returns the name, which is also what screen readers announce for the row.</summary>
    public override string ToString() => Name;
}
