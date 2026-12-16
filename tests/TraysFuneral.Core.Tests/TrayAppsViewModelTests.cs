using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;
using TraysFuneral.Core.ViewModels;

namespace TraysFuneral.Core.Tests;

public class TrayAppsViewModelTests
{
    private readonly FakeTrayIconSource _icons = new();
    private readonly FakeProcessHost _host = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly TrayAppsViewModel _viewModel;

    public TrayAppsViewModelTests()
    {
        var service = new TrayAppService(_icons, _host, TestSystem.Guard);
        _viewModel = new TrayAppsViewModel(service, _dialogs, new FakeLocalizer());
    }

    [Fact]
    public void Starts_ready()
        => Assert.Equal("StatusReady", _viewModel.StatusText);

    [Fact]
    public async Task Refresh_lists_the_apps_and_counts_them()
    {
        await LoadAsync("Discord", "Steam");

        Assert.Equal(new[] { "Discord", "Steam" }, _viewModel.Apps.Select(a => a.Name));
        Assert.Equal("StatusTrayFound[2]", _viewModel.StatusText);
    }

    [Fact]
    public async Task Empty_only_after_a_scan_that_found_nothing()
    {
        Assert.False(_viewModel.IsEmpty);

        await _viewModel.RefreshCommand.ExecuteAsync(null);
        Assert.True(_viewModel.IsEmpty);

        await LoadAsync("Discord");
        Assert.False(_viewModel.IsEmpty);
    }

    [Fact]
    public async Task A_failed_scan_is_not_shown_as_empty()
    {
        _icons.Failure = new InvalidOperationException("UI Automation is not available");

        await _viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.False(_viewModel.IsEmpty);
    }

    [Fact]
    public async Task Refresh_reports_a_failed_scan()
    {
        _icons.Failure = new InvalidOperationException("UI Automation is not available");

        await _viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.Empty(_viewModel.Apps);
        Assert.Equal("StatusScanFailed", _viewModel.StatusText);
    }

    [Fact]
    public async Task Select_all_selects_everything_then_clears_it()
    {
        await LoadAsync("Discord", "Steam");
        _viewModel.Apps[0].IsSelected = true;

        _viewModel.ToggleSelectAllCommand.Execute(null);
        Assert.All(_viewModel.Apps, a => Assert.True(a.IsSelected));

        _viewModel.ToggleSelectAllCommand.Execute(null);
        Assert.All(_viewModel.Apps, a => Assert.False(a.IsSelected));
    }

    [Fact]
    public async Task End_selected_with_nothing_selected_asks_nothing()
    {
        await LoadAsync("Discord");

        await _viewModel.EndSelectedCommand.ExecuteAsync(null);

        Assert.Empty(_dialogs.Requests);
        Assert.Equal("StatusNothingSelected", _viewModel.StatusText);
    }

    [Fact]
    public async Task End_selected_ends_nothing_when_the_user_cancels()
    {
        await LoadAsync("Discord", "Steam");
        _viewModel.Apps[0].IsSelected = true;
        _dialogs.Answer = false;

        await _viewModel.EndSelectedCommand.ExecuteAsync(null);

        var request = Assert.Single(_dialogs.Requests);
        Assert.Equal("ConfirmEndTitle", request.Title);
        Assert.Contains("Discord", request.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Steam", request.Message, StringComparison.Ordinal);
        Assert.Empty(_host.Killed);
        Assert.True(_viewModel.Apps[0].IsRunning);
    }

    [Fact]
    public async Task End_selected_ends_the_selected_apps_after_confirming()
    {
        await LoadAsync("Discord", "Steam");
        _viewModel.Apps[0].IsSelected = true;

        await _viewModel.EndSelectedCommand.ExecuteAsync(null);

        Assert.Equal(2000, Assert.Single(_host.Killed).Pid);
        Assert.False(_viewModel.Apps[0].IsRunning);
        Assert.False(_viewModel.Apps[0].IsSelected);
        Assert.True(_viewModel.Apps[1].IsRunning);
        Assert.Equal("StatusEnded[1,1]", _viewModel.StatusText);
    }

    [Fact]
    public async Task End_all_ends_every_running_app()
    {
        await LoadAsync("Discord", "Steam");

        await _viewModel.EndAllCommand.ExecuteAsync(null);

        Assert.Equal("ConfirmEndAllTitle", Assert.Single(_dialogs.Requests).Title);
        Assert.All(_viewModel.Apps, a => Assert.False(a.IsRunning));
        Assert.Equal("StatusEnded[2,2]", _viewModel.StatusText);
    }

    [Fact]
    public async Task End_all_reports_when_nothing_ended()
    {
        await LoadAsync("Discord");
        _host.KillSucceeds = false;

        await _viewModel.EndAllCommand.ExecuteAsync(null);

        Assert.True(_viewModel.Apps[0].IsRunning);
        Assert.Equal("StatusEndFailed", _viewModel.StatusText);
    }

    [Fact]
    public async Task A_row_ends_its_app_without_a_dialog()
    {
        await LoadAsync("Discord");

        await _viewModel.EndAppCommand.ExecuteAsync(_viewModel.Apps[0]);

        Assert.Empty(_dialogs.Requests);
        Assert.False(_viewModel.Apps[0].IsRunning);
        Assert.Equal("StatusEndedOne[Discord]", _viewModel.StatusText);
    }

    [Fact]
    public async Task Start_selected_starts_stopped_apps_again()
    {
        await LoadAsync("Discord", "Steam");
        await _viewModel.EndAllCommand.ExecuteAsync(null);
        _viewModel.ToggleSelectAllCommand.Execute(null);

        await _viewModel.StartSelectedCommand.ExecuteAsync(null);

        Assert.All(_viewModel.Apps, a => Assert.True(a.IsRunning));
        Assert.Equal(2, _host.StartedPaths.Count);
        Assert.Equal("StatusStarted[2,2]", _viewModel.StatusText);
    }

    [Fact]
    public async Task Start_selected_ignores_running_apps()
    {
        await LoadAsync("Discord");
        _viewModel.Apps[0].IsSelected = true;

        await _viewModel.StartSelectedCommand.ExecuteAsync(null);

        Assert.Empty(_host.StartedPaths);
        Assert.Equal("StatusNothingSelected", _viewModel.StatusText);
    }

    [Fact]
    public async Task A_row_reports_a_failed_start()
    {
        await LoadAsync("Discord");
        await _viewModel.EndAppCommand.ExecuteAsync(_viewModel.Apps[0]);
        _host.StartSucceeds = false;

        await _viewModel.StartAppCommand.ExecuteAsync(_viewModel.Apps[0]);

        Assert.False(_viewModel.Apps[0].IsRunning);
        Assert.Equal("StatusStartOneFailed[Discord]", _viewModel.StatusText);
    }

    private async Task LoadAsync(params string[] names)
    {
        for (var i = 0; i < names.Length; i++)
        {
            _host.Add(2000 + i, names[i]);
            _icons.Icons.Add(new TrayIcon(2000 + i, names[i]));
        }

        await _viewModel.RefreshCommand.ExecuteAsync(null);
    }
}
