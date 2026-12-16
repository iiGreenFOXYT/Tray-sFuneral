#if UPDATER
using Velopack;
using Velopack.Sources;
using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="IUpdater"/> with Velopack (MIT, https://velopack.io) and this repository's GitHub Releases. Each release
/// carries one feed per architecture (<c>releases.win-x64.json</c>, <c>releases.win-arm64.json</c>), written by
/// <c>vpk pack</c> in release.yml, with the SHA-1 and SHA-256 of every package. Velopack downloads the delta packages
/// from the installed version when it can, the full package when it cannot, and refuses a package whose hash does not
/// match the feed. Every address must be HTTPS (<see cref="HttpsOnlyDownloader"/>). The builds are not code signed yet,
/// so the hash in the feed is the check; see docs/RELEASING.md.
/// </summary>
internal sealed class VelopackUpdater : IUpdater
{
    /// <summary>The repository whose releases are the update feed.</summary>
    internal const string RepositoryUrl = "https://github.com/iiGreenFOXYT/Tray-sFuneral";

    private readonly UpdateManager? _installed;

    /// <summary>Reads how this copy was installed. Cheap: no network.</summary>
    public VelopackUpdater()
    {
        try
        {
            _installed = Create(includePrereleases: false);
            Kind = _installed.IsInstalled ? UpdaterKind.Installed : UpdaterKind.NotInstalled;
            CurrentVersion = _installed.CurrentVersion?.ToString() ?? AppLog.Version;
        }
        catch (Exception ex)
        {
            AppLog.Error("Velopack could not read this installation", ex);
            Kind = UpdaterKind.NotInstalled;
            CurrentVersion = AppLog.Version;
        }
    }

    /// <inheritdoc />
    public UpdaterKind Kind { get; }

    /// <inheritdoc />
    public string CurrentVersion { get; }

    /// <inheritdoc />
    public UpdateRelease? Pending
    {
        get
        {
            try
            {
                return Kind == UpdaterKind.Installed && _installed?.UpdatePendingRestart is { } asset
                    ? new UpdateRelease(asset.Version.ToString(), asset.NotesMarkdown ?? "") { Handle = asset }
                    : null;
            }
            catch (Exception ex)
            {
                AppLog.Error("Could not read the update that waits for a restart", ex);
                return null;
            }
        }
    }

    /// <inheritdoc />
    public async Task<UpdateRelease?> CheckAsync(bool includePrereleases, CancellationToken cancellationToken)
    {
        try
        {
            var manager = Create(includePrereleases);
            var info = await manager.CheckForUpdatesAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
            if (info is null)
            {
                AppLog.Info($"Update check ({(includePrereleases ? "pre-release" : "stable")}): {CurrentVersion} is the newest.");
                return null;
            }

            var target = info.TargetFullRelease;
            AppLog.Info($"Update check: found {target.Version} ({info.DeltasToTarget.Length} delta packages from {CurrentVersion}).");
            return new UpdateRelease(target.Version.ToString(), target.NotesMarkdown ?? "") { Handle = new Found(manager, info) };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            AppLog.Error("Update check failed", ex);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task DownloadAsync(UpdateRelease release, Action<int> progress, CancellationToken cancellationToken)
    {
        if (release.Handle is not Found found)
            throw new ArgumentException("This release did not come from CheckAsync.", nameof(release));

        try
        {
            // Velopack checks the downloaded package against the SHA in the feed and throws if it does not match.
            await found.Manager.DownloadUpdatesAsync(found.Info, progress, cancellationToken).ConfigureAwait(false);
            AppLog.Info($"Downloaded and verified {release.Version}.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            AppLog.Error($"Downloading {release.Version} failed", ex);
            throw;
        }
    }

    /// <inheritdoc />
    public void InstallOnExit(UpdateRelease release)
    {
        var asset = release.Handle switch
        {
            Found found => found.Info.TargetFullRelease,
            VelopackAsset pending => pending,
            _ => throw new ArgumentException("This release was not downloaded.", nameof(release)),
        };

        if (_installed is null)
            throw new InvalidOperationException("This copy is not installed.");

        AppLog.Info($"Installing {asset.Version} once the app exits.");
        _installed.WaitExitThenApplyUpdates(asset, true, true, []);
    }

    private static UpdateManager Create(bool includePrereleases)
        => new(new GithubSource(RepositoryUrl, null, includePrereleases, new HttpsOnlyDownloader()));

    private sealed record Found(UpdateManager Manager, UpdateInfo Info);
}

/// <summary>Velopack's downloader, refusing any address that is not HTTPS. HttpClient never follows a redirect from HTTPS to HTTP.</summary>
internal sealed class HttpsOnlyDownloader : IFileDownloader
{
    private readonly HttpClientFileDownloader _inner = new();

    /// <inheritdoc />
    public Task DownloadFile(string url, string targetFile, Action<int> progress, IDictionary<string, string>? headers = null, double timeout = 30, CancellationToken cancelToken = default)
        => _inner.DownloadFile(Https(url), targetFile, progress, headers, timeout, cancelToken);

    /// <inheritdoc />
    public Task<byte[]> DownloadBytes(string url, IDictionary<string, string>? headers = null, double timeout = 30)
        => _inner.DownloadBytes(Https(url), headers, timeout);

    /// <inheritdoc />
    public Task<string> DownloadString(string url, IDictionary<string, string>? headers = null, double timeout = 30)
        => _inner.DownloadString(Https(url), headers, timeout);

    private static string Https(string url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            ? url
            : throw new InvalidOperationException($"Refusing to download over anything but HTTPS: {url}");
}
#endif
