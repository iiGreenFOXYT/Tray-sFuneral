using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Presentation;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;
using TraysFuneral.Core.ViewModels;

namespace TraysFuneral.Core.Tests;

public class UpdatesViewModelTests
{
    private readonly FakeUpdater _updater = new();
    private readonly SettingsService _settings = new(new FakeSettingsFile());

    private (UpdateService Service, UpdatesViewModel ViewModel) Create()
    {
        var service = new UpdateService(_updater, new FakeNetworkStatus(), _settings, new FakeClock(DateTimeOffset.UnixEpoch));
        return (service, new UpdatesViewModel(service, new FakeLocalizer()));
    }

    [Fact]
    public void Shows_the_version_and_the_saved_choices()
    {
        _settings.Update(s =>
        {
            s.AutomaticUpdates = false;
            s.UpdateChannel = UpdateChannel.PreRelease;
        });

        var (_, viewModel) = Create();

        Assert.True(viewModel.IsAvailable);
        Assert.Equal("UpdateVersion[0.1.0]", viewModel.VersionText);
        Assert.False(viewModel.AutomaticChecks);
        Assert.Equal(1, viewModel.ChannelIndex);
        Assert.False(viewModel.CanRestart);
    }

    [Fact]
    public void Changing_the_choices_saves_them()
    {
        var (service, viewModel) = Create();

        viewModel.AutomaticChecks = false;
        viewModel.ChannelIndex = 1;

        Assert.False(service.AutomaticChecks);
        Assert.Equal(UpdateChannel.PreRelease, _settings.Current.UpdateChannel);
    }

    [Fact]
    public async Task Check_shows_the_new_version_its_notes_and_restart()
    {
        _updater.Newer = new UpdateRelease("0.2.0", "## Added\n- **Volume** sliders");
        var (_, viewModel) = Create();

        await viewModel.CheckCommand.ExecuteAsync(null);

        Assert.True(viewModel.CanRestart);
        Assert.False(viewModel.IsBusy);
        Assert.Equal("UpdateReady[0.2.0]", viewModel.StatusText);
        Assert.True(viewModel.HasNotes);
        Assert.Equal("UpdateNotesHeader[0.2.0]", viewModel.NotesHeader);
        Assert.Equal("Added\n\u2022 Volume sliders", viewModel.NotesText);
    }

    [Fact]
    public async Task Up_to_date_says_so()
    {
        var (_, viewModel) = Create();

        await viewModel.CheckCommand.ExecuteAsync(null);

        Assert.StartsWith("UpdateUpToDate[", viewModel.StatusText, StringComparison.Ordinal);
        Assert.False(viewModel.HasNotes);
    }

    [Theory]
    [InlineData(UpdaterKind.Store, "UpdateNoteStore")]
    [InlineData(UpdaterKind.NotInstalled, "UpdateNoteNotInstalled")]
    public void A_copy_that_does_not_update_itself_says_why_and_offers_no_check(UpdaterKind kind, string note)
    {
        _updater.Kind = kind;

        var (_, viewModel) = Create();

        Assert.True(viewModel.IsUnavailable);
        Assert.Equal(note, viewModel.UnavailableNote);
        Assert.False(viewModel.CheckCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_disposed_view_model_stops_following_the_service()
    {
        _updater.Newer = new UpdateRelease("0.2.0", "");
        var (service, viewModel) = Create();
        viewModel.Dispose();

        await service.CheckNowAsync();

        Assert.False(viewModel.CanRestart);
    }

    [Fact]
    public void Release_notes_become_plain_text()
    {
        const string markdown = """
            ## [0.2.0] - 2027-01-10

            ### Added
            - Per-app **volume** sliders, from
              [EarTrumpet's idea](https://github.com/File-New-Project/EarTrumpet).
            - `--tray-report` lists pinned apps

            ```
            code is dropped
            ```
            """;

        Assert.Equal(
            "[0.2.0] - 2027-01-10\n\nAdded\n\u2022 Per-app volume sliders, from EarTrumpet's idea.\n\u2022 --tray-report lists pinned apps",
            ReleaseNotes.ToPlainText(markdown));
        Assert.Equal("", ReleaseNotes.ToPlainText("  "));
        Assert.Equal(ReleaseNotes.MaxLength + 1, ReleaseNotes.ToPlainText(new string('a', 9000)).Length);
    }
}
