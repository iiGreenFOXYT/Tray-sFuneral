using TraysFuneral.Core.Models;
using TraysFuneral.Core.Safety;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;
using TraysFuneral.Core.ViewModels;

namespace TraysFuneral.Core.Tests;

public class StartupViewModelTests
{
    private readonly FakeStartupStore _store = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeShellService _explorer = new();
    private readonly StartupViewModel _viewModel;

    public StartupViewModelTests()
    {
        var localizer = new FakeLocalizer();
        _viewModel = new StartupViewModel(new StartupService(_store, TestSystem.Guard, localizer), _dialogs, localizer, _explorer);
        _store.Run[StartupScope.CurrentUser].AddRange([
            new StartupValue("Steam", @"C:\Program Files\Steam\steam.exe"),
            new StartupValue("Discord", @"C:\Users\me\AppData\Local\Discord\Update.exe --processStart Discord.exe"),
        ]);
        _store.Run[StartupScope.AllUsers].Add(new StartupValue("Vendor", @"C:\Program Files\Vendor\agent.exe"));
    }

    [Fact]
    public async Task Refresh_lists_the_entries_and_counts_them()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "Steam", "Discord", "Vendor" }, _viewModel.Entries.Select(e => e.Name));
        Assert.Equal("StatusStartupFound[3]", _viewModel.StatusText);
    }

    [Fact]
    public async Task Empty_only_after_a_load_that_found_nothing()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);
        Assert.False(_viewModel.IsEmpty);

        foreach (var list in _store.Run.Values)
            list.Clear();
        await _viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.True(_viewModel.IsEmpty);
    }

    [Fact]
    public async Task Select_all_skips_read_only_entries()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);

        _viewModel.ToggleSelectAllCommand.Execute(null);

        Assert.Equal(new[] { true, true, false }, _viewModel.Entries.Select(e => e.IsSelected));
    }

    [Fact]
    public async Task Disable_changes_nothing_when_the_user_cancels()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);
        _viewModel.Entries[0].IsSelected = true;
        _dialogs.Answer = false;

        await _viewModel.DisableSelectedCommand.ExecuteAsync(null);

        Assert.Equal("ConfirmDisableTitle", Assert.Single(_dialogs.Requests).Title);
        Assert.Empty(_store.Approvals);
    }

    [Fact]
    public async Task Disable_then_enable_round_trips_through_windows()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);
        _viewModel.Entries[0].IsSelected = true;

        await _viewModel.DisableSelectedCommand.ExecuteAsync(null);

        Assert.False(_store.IsEnabled(ApprovalList.Run, "Steam"));
        Assert.False(_viewModel.Entries[0].IsEnabled); // Reloaded from the store.
        Assert.Equal("StatusDisabledCount[1,1]", _viewModel.StatusText);

        _viewModel.Entries[0].IsSelected = true;
        await _viewModel.EnableSelectedCommand.ExecuteAsync(null);

        Assert.True(_store.IsEnabled(ApprovalList.Run, "Steam"));
        Assert.True(_viewModel.Entries[0].IsEnabled);
        Assert.Equal("StatusEnabledCount[1,1]", _viewModel.StatusText);
    }

    [Fact]
    public async Task Disable_reports_a_denied_write()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);
        _viewModel.Entries[0].IsSelected = true;
        _store.WritesDenied = true;

        await _viewModel.DisableSelectedCommand.ExecuteAsync(null);

        Assert.Equal("StatusDisableFailed", _viewModel.StatusText);
    }

    [Fact]
    public async Task Enable_with_nothing_disabled_selected_does_nothing()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);
        _viewModel.Entries[0].IsSelected = true;

        await _viewModel.EnableSelectedCommand.ExecuteAsync(null);

        Assert.Empty(_store.Approvals);
        Assert.Equal("StatusNothingSelected", _viewModel.StatusText);
    }

    [Fact]
    public async Task A_read_only_entry_is_never_disabled_even_if_selected()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);
        _viewModel.Entries[2].IsSelected = true;

        await _viewModel.DisableSelectedCommand.ExecuteAsync(null);

        Assert.Empty(_dialogs.Requests);
        Assert.Empty(_store.Approvals);
    }

    [Fact]
    public async Task The_search_box_narrows_the_list_and_bulk_actions_follow_it()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);
        _viewModel.ToggleSelectAllCommand.Execute(null);

        _viewModel.FilterText = "discord";
        Assert.Equal(new[] { "Discord" }, _viewModel.Entries.Select(e => e.Name));
        await _viewModel.DisableSelectedCommand.ExecuteAsync(null);

        Assert.DoesNotContain("Steam", Assert.Single(_dialogs.Requests).Message, StringComparison.Ordinal);
        Assert.True(_store.IsEnabled(ApprovalList.Run, "Steam"));
        Assert.False(_store.IsEnabled(ApprovalList.Run, "Discord"));
    }

    [Fact]
    public async Task No_matches_is_not_empty()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);

        _viewModel.FilterText = "zoom";

        Assert.True(_viewModel.NoMatches);
        Assert.False(_viewModel.IsEmpty);
    }

    [Fact]
    public async Task Open_file_location_shows_the_program_the_entry_starts()
    {
        await _viewModel.RefreshCommand.ExecuteAsync(null);

        await _viewModel.OpenFileLocationCommand.ExecuteAsync(_viewModel.Entries[0]);

        Assert.Equal(new[] { @"C:\Program Files\Steam\steam.exe" }, _explorer.Shown);
    }

    [Fact]
    public async Task Open_file_location_reports_an_entry_without_a_path()
    {
        _store.Run[StartupScope.CurrentUser].Add(new StartupValue("Bare", "agent.exe"));
        await _viewModel.RefreshCommand.ExecuteAsync(null);

        await _viewModel.OpenFileLocationCommand.ExecuteAsync(_viewModel.Entries.Single(e => e.Name == "Bare"));

        Assert.Empty(_explorer.Shown);
        Assert.Equal("StatusOpenLocationFailed[Bare]", _viewModel.StatusText);
    }

    [Fact]
    public async Task A_failed_load_says_so_in_the_list()
    {
        var failing = new StartupViewModel(new FailingStartupService(), _dialogs, new FakeLocalizer(), _explorer);

        await failing.RefreshCommand.ExecuteAsync(null);

        Assert.True(failing.LoadFailed);
        Assert.False(failing.IsEmpty);
        Assert.Equal("StatusStartupFailed", failing.StatusText);
    }

    [Fact]
    public void The_confirmation_lists_at_most_eight_names()
    {
        var names = Enumerable.Range(1, 10).Select(i => $"App {i}").ToList();

        var request = ConfirmRequest.For(new FakeLocalizer(), "Title", "Message", "Button", names);

        Assert.Contains("\u2022 App 8", request.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("App 9", request.Message, StringComparison.Ordinal);
        Assert.EndsWith("ConfirmMore[2]", request.Message, StringComparison.Ordinal);
        Assert.Equal(("Title", "Button"), (request.Title, request.PrimaryButton));
    }
}

/// <summary>A startup service whose every load fails.</summary>
internal sealed class FailingStartupService : IStartupService
{
    public Task<IReadOnlyList<StartupEntry>> LoadAsync(CancellationToken cancellationToken = default)
        => Task.FromException<IReadOnlyList<StartupEntry>>(new InvalidOperationException("registry unavailable"));

    public Task<bool> SetEnabledAsync(StartupEntry entry, bool enabled, CancellationToken cancellationToken = default)
        => Task.FromResult(false);
}
