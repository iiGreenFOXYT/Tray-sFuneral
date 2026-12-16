using System.Diagnostics;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Services;

/// <summary>
/// When and how the app updates itself. Automatic checks run quietly: the first a little after start-up, then once a
/// day (the time of the last check is saved, so a PC that restarts every day still checks only once), never on a
/// metered connection and never while the user has turned them off. A check that finds a newer version downloads it;
/// the update is installed when the user chooses "Restart to update", or else the next time the app starts.
/// A check the user asks for runs whatever the connection, because the user asked.
/// One check or download runs at a time. Nothing here throws to the caller.
/// </summary>
public sealed class UpdateService
{
    /// <summary>The time between automatic checks.</summary>
    public static readonly TimeSpan CheckInterval = TimeSpan.FromDays(1);

    /// <summary>How long after start-up the first automatic check waits, so it never slows the start.</summary>
    public static readonly TimeSpan FirstCheckDelay = TimeSpan.FromSeconds(45);

    /// <summary>How often the schedule wakes to see whether a check is due.</summary>
    public static readonly TimeSpan ScheduleTick = TimeSpan.FromHours(1);

    private readonly IUpdater _updater;
    private readonly INetworkStatus _network;
    private readonly SettingsService _settings;
    private readonly TimeProvider _clock;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Creates the service. <paramref name="clock"/> is for tests; the app uses the system clock.</summary>
    public UpdateService(IUpdater updater, INetworkStatus network, SettingsService settings, TimeProvider? clock = null)
    {
        _updater = updater;
        _network = network;
        _settings = settings;
        _clock = clock ?? TimeProvider.System;

        if (updater.Kind != UpdaterKind.Installed)
        {
            Status = UpdateStatus.Unavailable;
        }
        else if (updater.Pending is { } pending)
        {
            Status = UpdateStatus.ReadyToRestart;
            Release = pending;
        }
    }

    /// <summary>Raised, on any thread, when <see cref="Status"/>, <see cref="Release"/> or <see cref="Progress"/> changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised when the user chose "Restart to update": the app should exit now, and the update starts it again.</summary>
    public event EventHandler? ExitRequested;

    /// <summary>Gets whether this copy can update itself, and if not, why.</summary>
    public UpdaterKind Kind => _updater.Kind;

    /// <summary>Gets the version that runs.</summary>
    public string CurrentVersion => _updater.CurrentVersion;

    /// <summary>Gets what the updater is doing, or what the last check found.</summary>
    public UpdateStatus Status { get; private set; } = UpdateStatus.Idle;

    /// <summary>Gets the newer version being downloaded or ready to install, or null.</summary>
    public UpdateRelease? Release { get; private set; }

    /// <summary>Gets the download's progress, 0 to 100, while <see cref="Status"/> is <see cref="UpdateStatus.Downloading"/>.</summary>
    public int Progress { get; private set; }

    /// <summary>Gets when the last check finished, or null.</summary>
    public DateTimeOffset? LastCheck => _settings.Current.LastUpdateCheck;

    /// <summary>Gets or sets whether the app checks by itself. Saved.</summary>
    public bool AutomaticChecks
    {
        get => _settings.Current.AutomaticUpdates;
        set => _settings.Update(s => s.AutomaticUpdates = value);
    }

    /// <summary>Gets or sets which releases count as updates. Saved.</summary>
    public UpdateChannel Channel
    {
        get => _settings.Current.UpdateChannel;
        set => _settings.Update(s => s.UpdateChannel = Enum.IsDefined(value) ? value : UpdateChannel.Stable);
    }

    /// <summary>
    /// Gets the release notes of the version that runs, when the app downloaded it as an update, so they can still be
    /// read after the restart. Null otherwise.
    /// </summary>
    public string? CurrentVersionNotes
        => _settings.Current is { DownloadedVersion: { } version, DownloadedNotes: { Length: > 0 } notes }
           && string.Equals(version, CurrentVersion, StringComparison.OrdinalIgnoreCase)
            ? notes
            : null;

    /// <summary>Whether an automatic check is due at <paramref name="now"/>: on, not busy, nothing waiting, a day since the last.</summary>
    public bool IsDue(DateTimeOffset now)
    {
        if (Kind != UpdaterKind.Installed || !AutomaticChecks)
            return false;
        if (Status is UpdateStatus.Checking or UpdateStatus.Downloading or UpdateStatus.ReadyToRestart)
            return false;

        // A last check in the future means the clock was moved back; check rather than wait for it.
        var last = LastCheck;
        return last is null || last > now || now - last >= CheckInterval;
    }

    /// <summary>Checks, and downloads what it finds, if a check is due and the connection is not metered.</summary>
    /// <returns>True when a check ran.</returns>
    public async Task<bool> CheckAutomaticallyAsync(CancellationToken cancellationToken = default)
    {
        if (!IsDue(_clock.GetUtcNow()))
            return false;

        // Metered or offline: try again at the next tick, without recording a check.
        if (_network.Current != NetworkState.Unrestricted)
            return false;

        return await RunAsync(manual: false, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The "Check for updates" button: checks now on any connection, and downloads what it finds.</summary>
    public Task CheckNowAsync(CancellationToken cancellationToken = default) => RunAsync(manual: true, cancellationToken);

    /// <summary>The "Restart to update" button: installs the downloaded update once the app has exited, then starts it.</summary>
    public void RestartToUpdate()
    {
        if (Status != UpdateStatus.ReadyToRestart || Release is not { } release)
            return;

        try
        {
            _updater.InstallOnExit(release);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not start the update: {ex.Message}");
            Set(UpdateStatus.Failed, release);
            return;
        }

        ExitRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Runs the automatic checks until <paramref name="cancellationToken"/> is cancelled.</summary>
    public async Task RunScheduleAsync(CancellationToken cancellationToken)
    {
        if (Kind != UpdaterKind.Installed)
            return;

        try
        {
            await Task.Delay(FirstCheckDelay, _clock, cancellationToken).ConfigureAwait(false);
            while (true)
            {
                await CheckAutomaticallyAsync(cancellationToken).ConfigureAwait(false);
                await Task.Delay(ScheduleTick, _clock, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // The app is exiting.
        }
    }

    private async Task<bool> RunAsync(bool manual, CancellationToken cancellationToken)
    {
        if (Kind != UpdaterKind.Installed)
            return false;

        // One at a time: a click while a check runs waits for nothing and changes nothing; the running one reports.
        if (!await _gate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
            return false;

        try
        {
            if (manual && _network.Current == NetworkState.Offline)
            {
                Set(UpdateStatus.Offline, Release);
                return false;
            }

            var waiting = Status == UpdateStatus.ReadyToRestart ? Release : null;
            Set(UpdateStatus.Checking, waiting);

            UpdateRelease? found;
            try
            {
                found = await _updater.CheckAsync(Channel == UpdateChannel.PreRelease, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Debug.WriteLine($"Update check failed: {ex.Message}");
                RecordCheck();
                Set(waiting is null ? UpdateStatus.Failed : UpdateStatus.ReadyToRestart, waiting);
                return true;
            }

            RecordCheck();
            if (found is null)
            {
                Set(waiting is null ? UpdateStatus.UpToDate : UpdateStatus.ReadyToRestart, waiting);
                return true;
            }

            if (waiting is not null && string.Equals(waiting.Version, found.Version, StringComparison.OrdinalIgnoreCase))
            {
                Set(UpdateStatus.ReadyToRestart, waiting);
                return true;
            }

            Set(UpdateStatus.Downloading, found);
            try
            {
                await _updater.DownloadAsync(found, SetProgress, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Debug.WriteLine($"Update download failed: {ex.Message}");
                Set(UpdateStatus.Failed, found);
                return true;
            }

            _settings.Update(s =>
            {
                s.DownloadedVersion = found.Version;
                s.DownloadedNotes = found.Notes;
            });
            Set(UpdateStatus.ReadyToRestart, found);
            return true;
        }
        catch (OperationCanceledException)
        {
            Set(UpdateStatus.Idle, null);
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    private void RecordCheck() => _settings.Update(s => s.LastUpdateCheck = _clock.GetUtcNow());

    private void SetProgress(int percent)
    {
        var clamped = Math.Clamp(percent, 0, 100);
        if (clamped == Progress)
            return;

        Progress = clamped;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Set(UpdateStatus status, UpdateRelease? release)
    {
        Status = status;
        Release = release;
        Progress = 0;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>What the updater is doing, or what the last check found.</summary>
public enum UpdateStatus
{
    /// <summary>No check yet since the app started.</summary>
    Idle,

    /// <summary>Asking the update feed.</summary>
    Checking,

    /// <summary>The newest version runs.</summary>
    UpToDate,

    /// <summary>Downloading a newer version.</summary>
    Downloading,

    /// <summary>A newer version is downloaded and checked; it installs on restart.</summary>
    ReadyToRestart,

    /// <summary>The last check or download failed.</summary>
    Failed,

    /// <summary>A check was asked for with no internet connection.</summary>
    Offline,

    /// <summary>This copy does not update itself (the Store build, or a build that was not installed).</summary>
    Unavailable,
}
