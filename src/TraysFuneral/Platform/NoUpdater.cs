using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="IUpdater"/> for copies that do not update themselves: the Store build (the Store updates it) and builds
/// made without the updater. It never touches the network.
/// </summary>
internal sealed class NoUpdater(UpdaterKind kind) : IUpdater
{
    /// <inheritdoc />
    public UpdaterKind Kind { get; } = kind;

    /// <inheritdoc />
    public string CurrentVersion => AppLog.Version;

    /// <inheritdoc />
    public UpdateRelease? Pending => null;

    /// <inheritdoc />
    public Task<UpdateRelease?> CheckAsync(bool includePrereleases, CancellationToken cancellationToken)
        => Task.FromResult<UpdateRelease?>(null);

    /// <inheritdoc />
    public Task DownloadAsync(UpdateRelease release, Action<int> progress, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <inheritdoc />
    public void InstallOnExit(UpdateRelease release)
    {
    }
}
