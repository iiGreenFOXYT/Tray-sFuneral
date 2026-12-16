namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// Finds, downloads and installs new versions of the app. The Windows implementation uses Velopack and the GitHub
/// Releases of this repository; the Store build has none, because the Microsoft Store updates it.
/// </summary>
public interface IUpdater
{
    /// <summary>Gets whether this copy can update itself, and if not, why.</summary>
    UpdaterKind Kind { get; }

    /// <summary>Gets the version that runs, for example <c>0.1.0</c>.</summary>
    string CurrentVersion { get; }

    /// <summary>Gets an update that was downloaded earlier and waits for a restart, or null.</summary>
    UpdateRelease? Pending { get; }

    /// <summary>Asks the update feed for a newer version.</summary>
    /// <param name="includePrereleases">True for the Pre-release channel: pre-releases count as well as stable releases.</param>
    /// <param name="cancellationToken">Stops the check.</param>
    /// <returns>The newer version, or null when this one is the newest.</returns>
    Task<UpdateRelease?> CheckAsync(bool includePrereleases, CancellationToken cancellationToken);

    /// <summary>Downloads <paramref name="release"/> and checks it against the hash in the feed.</summary>
    /// <param name="release">What <see cref="CheckAsync"/> found.</param>
    /// <param name="progress">Called with 0 to 100 as the download goes.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    Task DownloadAsync(UpdateRelease release, Action<int> progress, CancellationToken cancellationToken);

    /// <summary>
    /// Arranges for the downloaded update to be installed as soon as this process exits, then started again. The caller
    /// exits the app afterwards, so the tray icon and the shortcut are cleaned up as on a normal exit.
    /// </summary>
    void InstallOnExit(UpdateRelease release);
}

/// <summary>Whether a copy of the app can update itself.</summary>
public enum UpdaterKind
{
    /// <summary>Installed with Setup.exe or run from the portable zip: it updates from GitHub Releases.</summary>
    Installed,

    /// <summary>The Microsoft Store build: the Store updates it.</summary>
    Store,

    /// <summary>A build that was not installed by Velopack, for example one built from source or a CI artifact.</summary>
    NotInstalled,
}

/// <summary>A version on the update feed.</summary>
/// <param name="Version">Its version, for example <c>0.2.0</c> or <c>0.2.0-beta.1</c>.</param>
/// <param name="Notes">Its release notes in Markdown, the same text as on its GitHub release. May be empty.</param>
public sealed record UpdateRelease(string Version, string Notes)
{
    /// <summary>Gets what the implementation needs to download and install it. Core never reads it.</summary>
    public object? Handle { get; init; }
}
