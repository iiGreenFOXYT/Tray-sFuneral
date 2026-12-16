using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Core.Tests.Fakes;

/// <summary>An updater whose feed, downloads and failures the test sets.</summary>
internal sealed class FakeUpdater : IUpdater
{
    public UpdaterKind Kind { get; set; } = UpdaterKind.Installed;

    public string CurrentVersion { get; set; } = "0.1.0";

    public UpdateRelease? Pending { get; set; }

    /// <summary>What the feed has that is newer, or null.</summary>
    public UpdateRelease? Newer { get; set; }

    public bool CheckThrows { get; set; }

    public bool DownloadThrows { get; set; }

    /// <summary>Set to hold a check open until the test completes it.</summary>
    public TaskCompletionSource? HoldCheck { get; set; }

    public List<bool> Checks { get; } = [];

    public List<string> Downloads { get; } = [];

    public UpdateRelease? Installed { get; private set; }

    public async Task<UpdateRelease?> CheckAsync(bool includePrereleases, CancellationToken cancellationToken)
    {
        Checks.Add(includePrereleases);
        if (HoldCheck is { } hold)
            await hold.Task;
        if (CheckThrows)
            throw new HttpRequestException("offline");
        return Newer;
    }

    public Task DownloadAsync(UpdateRelease release, Action<int> progress, CancellationToken cancellationToken)
    {
        if (DownloadThrows)
            throw new InvalidOperationException("Checksum mismatch");
        progress(50);
        progress(100);
        Downloads.Add(release.Version);
        return Task.CompletedTask;
    }

    public void InstallOnExit(UpdateRelease release) => Installed = release;
}

internal sealed class FakeNetworkStatus : INetworkStatus
{
    public NetworkState Current { get; set; } = NetworkState.Unrestricted;
}

/// <summary>A clock the test moves by hand.</summary>
internal sealed class FakeClock(DateTimeOffset start) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = start;

    public override DateTimeOffset GetUtcNow() => Now;
}
