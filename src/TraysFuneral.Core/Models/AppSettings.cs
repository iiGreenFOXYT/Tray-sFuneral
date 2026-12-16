namespace TraysFuneral.Core.Models;

/// <summary>
/// What the app remembers between runs. Saved as JSON by <see cref="Services.SettingsService"/>.
/// </summary>
public sealed class AppSettings
{
    /// <summary>Gets or sets the shortcut that opens the hub, as <see cref="Hotkey.ToString"/> writes it. Empty turns it off.</summary>
    public string Hotkey { get; set; } = Models.Hotkey.Default.ToString();

    /// <summary>Gets or sets whether "Show all icons" is on.</summary>
    public bool ShowAllIcons { get; set; }

    /// <summary>
    /// Gets or sets, while "Show all icons" is on, each NotifyIconSettings record's IsPromoted value from before the
    /// app changed it (null: the value did not exist). Turning the switch off writes these back.
    /// </summary>
    public Dictionary<string, int?> PriorPromotions { get; set; } = [];

    /// <summary>Gets or sets whether <see cref="PriorAutoTray"/> holds a value to put back (Windows 10).</summary>
    public bool HasPriorAutoTray { get; set; }

    /// <summary>Gets or sets the EnableAutoTray value from before the app changed it (Windows 10; null: not set).</summary>
    public int? PriorAutoTray { get; set; }

    /// <summary>Gets or sets the apps pinned to the top of the list, by program path.</summary>
    public List<PinnedApp> Pinned { get; set; } = [];

    /// <summary>Gets or sets whether the app checks for updates by itself (at start-up and then once a day). On by default.</summary>
    public bool AutomaticUpdates { get; set; } = true;

    /// <summary>Gets or sets which releases count as updates.</summary>
    public UpdateChannel UpdateChannel { get; set; }

    /// <summary>Gets or sets when the last update check finished, successful or not. Null before the first one.</summary>
    public DateTimeOffset? LastUpdateCheck { get; set; }

    /// <summary>Gets or sets the version whose notes <see cref="DownloadedNotes"/> holds: the last update downloaded.</summary>
    public string? DownloadedVersion { get; set; }

    /// <summary>Gets or sets the release notes of <see cref="DownloadedVersion"/>, shown again once it runs.</summary>
    public string? DownloadedNotes { get; set; }
}

/// <summary>Which releases count as updates.</summary>
public enum UpdateChannel
{
    /// <summary>Stable releases only.</summary>
    Stable,

    /// <summary>Pre-releases as well as stable releases.</summary>
    PreRelease,
}

/// <summary>An app the user pinned to the top of the list.</summary>
/// <param name="ExePath">The program's full path.</param>
/// <param name="Name">The name shown when the app is not running.</param>
public sealed record PinnedApp(string ExePath, string Name);
