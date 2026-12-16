using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;

namespace TraysFuneral.Core.Tests;

public class UpdateServiceTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 16, 9, 0, 0, TimeSpan.Zero);
    private static readonly UpdateRelease Next = new("0.1.1", "### Fixed\n- A thing");

    private readonly FakeUpdater _updater = new();
    private readonly FakeNetworkStatus _network = new();
    private readonly FakeSettingsFile _file = new();
    private readonly SettingsService _settings;
    private readonly FakeClock _clock = new(Start);

    public UpdateServiceTests() => _settings = new SettingsService(_file);

    private UpdateService Create() => new(_updater, _network, _settings, _clock);

    [Fact]
    public void Automatic_checks_are_on_and_stable_by_default()
    {
        var service = Create();

        Assert.True(service.AutomaticChecks);
        Assert.Equal(UpdateChannel.Stable, service.Channel);
        Assert.True(service.IsDue(Start));
    }

    [Fact]
    public async Task An_automatic_check_downloads_the_new_version_and_waits_for_a_restart()
    {
        _updater.Newer = Next;
        var service = Create();

        Assert.True(await service.CheckAutomaticallyAsync());

        Assert.Equal(UpdateStatus.ReadyToRestart, service.Status);
        Assert.Equal(Next, service.Release);
        Assert.Equal(["0.1.1"], _updater.Downloads);
        Assert.Equal(Start, _settings.Current.LastUpdateCheck);
        Assert.Equal("0.1.1", _settings.Current.DownloadedVersion);
    }

    [Fact]
    public async Task Checks_at_most_once_a_day()
    {
        var service = Create();
        await service.CheckAutomaticallyAsync();
        Assert.Equal(UpdateStatus.UpToDate, service.Status);

        _clock.Now = Start.AddHours(23);
        Assert.False(await service.CheckAutomaticallyAsync());

        _clock.Now = Start.AddDays(1);
        Assert.True(await service.CheckAutomaticallyAsync());
        Assert.Equal(2, _updater.Checks.Count);
    }

    [Fact]
    public async Task The_last_check_is_remembered_across_restarts()
    {
        await Create().CheckAutomaticallyAsync();

        var afterRestart = new UpdateService(_updater, _network, new SettingsService(_file), _clock);
        _clock.Now = Start.AddHours(2);

        Assert.False(await afterRestart.CheckAutomaticallyAsync());
        Assert.Single(_updater.Checks);
    }

    [Fact]
    public async Task A_clock_moved_back_does_not_stop_the_checks()
    {
        _settings.Update(s => s.LastUpdateCheck = Start.AddDays(30));

        Assert.True(await Create().CheckAutomaticallyAsync());
    }

    [Theory]
    [InlineData(NetworkState.Metered)]
    [InlineData(NetworkState.Offline)]
    public async Task Automatic_checks_leave_metered_and_missing_connections_alone(NetworkState state)
    {
        _network.Current = state;
        var service = Create();

        Assert.False(await service.CheckAutomaticallyAsync());

        Assert.Empty(_updater.Checks);
        Assert.Null(_settings.Current.LastUpdateCheck);
        Assert.Equal(UpdateStatus.Idle, service.Status);
    }

    [Fact]
    public async Task A_check_the_user_asks_for_runs_on_a_metered_connection()
    {
        _network.Current = NetworkState.Metered;
        _updater.Newer = Next;
        var service = Create();

        await service.CheckNowAsync();

        Assert.Equal(UpdateStatus.ReadyToRestart, service.Status);
    }

    [Fact]
    public async Task A_check_the_user_asks_for_says_when_there_is_no_connection()
    {
        _network.Current = NetworkState.Offline;
        var service = Create();

        await service.CheckNowAsync();

        Assert.Equal(UpdateStatus.Offline, service.Status);
        Assert.Empty(_updater.Checks);
    }

    [Fact]
    public async Task Turned_off_means_no_automatic_checks_but_the_button_still_works()
    {
        var service = Create();
        service.AutomaticChecks = false;

        Assert.False(await service.CheckAutomaticallyAsync());
        Assert.False(new SettingsService(_file).Current.AutomaticUpdates);

        await service.CheckNowAsync();
        Assert.Single(_updater.Checks);
    }

    [Fact]
    public async Task The_pre_release_channel_asks_for_pre_releases()
    {
        var service = Create();
        await service.CheckNowAsync();
        service.Channel = UpdateChannel.PreRelease;
        await service.CheckNowAsync();

        Assert.Equal([false, true], _updater.Checks);
    }

    [Fact]
    public async Task A_failed_check_is_reported_and_counts_as_a_check()
    {
        _updater.CheckThrows = true;
        var service = Create();

        await service.CheckNowAsync();

        Assert.Equal(UpdateStatus.Failed, service.Status);
        Assert.Null(service.Release);
        Assert.Equal(Start, service.LastCheck);
    }

    [Fact]
    public async Task A_failed_download_keeps_the_version_it_was_for()
    {
        _updater.Newer = Next;
        _updater.DownloadThrows = true;
        var service = Create();

        await service.CheckNowAsync();

        Assert.Equal(UpdateStatus.Failed, service.Status);
        Assert.Equal(Next, service.Release);
        Assert.Null(_settings.Current.DownloadedVersion);
    }

    [Fact]
    public async Task One_check_at_a_time()
    {
        _updater.HoldCheck = new TaskCompletionSource();
        var service = Create();

        var first = service.CheckNowAsync();
        await service.CheckNowAsync();
        Assert.Equal(UpdateStatus.Checking, service.Status);
        _updater.HoldCheck.SetResult();
        await first;

        Assert.Single(_updater.Checks);
        Assert.Equal(UpdateStatus.UpToDate, service.Status);
    }

    [Fact]
    public void An_update_downloaded_earlier_waits_for_a_restart_from_the_start()
    {
        _updater.Pending = Next;
        var service = Create();

        Assert.Equal(UpdateStatus.ReadyToRestart, service.Status);
        Assert.False(service.IsDue(Start));
    }

    [Fact]
    public async Task A_check_with_an_update_waiting_keeps_it_when_nothing_newer_is_out()
    {
        _updater.Pending = Next;
        _updater.Newer = Next;
        var service = Create();

        await service.CheckNowAsync();

        Assert.Equal(UpdateStatus.ReadyToRestart, service.Status);
        Assert.Empty(_updater.Downloads);
    }

    [Fact]
    public async Task Restart_to_update_installs_on_exit_and_asks_the_app_to_exit()
    {
        _updater.Newer = Next;
        var service = Create();
        var exits = 0;
        service.ExitRequested += (_, _) => exits++;
        await service.CheckNowAsync();

        service.RestartToUpdate();

        Assert.Equal(Next, _updater.Installed);
        Assert.Equal(1, exits);
    }

    [Fact]
    public void Restart_does_nothing_without_a_downloaded_update()
    {
        var service = Create();
        var exits = 0;
        service.ExitRequested += (_, _) => exits++;

        service.RestartToUpdate();

        Assert.Null(_updater.Installed);
        Assert.Equal(0, exits);
    }

    [Theory]
    [InlineData(UpdaterKind.Store)]
    [InlineData(UpdaterKind.NotInstalled)]
    public async Task A_copy_that_does_not_update_itself_never_checks(UpdaterKind kind)
    {
        _updater.Kind = kind;
        var service = Create();

        await service.CheckNowAsync();
        await service.CheckAutomaticallyAsync();

        Assert.Equal(UpdateStatus.Unavailable, service.Status);
        Assert.Empty(_updater.Checks);
    }

    [Fact]
    public async Task The_notes_of_a_downloaded_version_stay_readable_once_it_runs()
    {
        _updater.Newer = Next;
        await Create().CheckNowAsync();

        _updater.CurrentVersion = "0.1.1";
        _updater.Newer = null;
        var afterUpdate = new UpdateService(_updater, _network, new SettingsService(_file), _clock);

        Assert.Equal(Next.Notes, afterUpdate.CurrentVersionNotes);
    }

    [Fact]
    public void A_channel_saved_by_hand_as_nonsense_reads_as_stable()
    {
        _file.Text = """{ "UpdateChannel": 7 }""";

        Assert.Equal(UpdateChannel.Stable, new SettingsService(_file).Current.UpdateChannel);
    }
}
