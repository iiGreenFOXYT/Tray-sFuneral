using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;
using TraysFuneral.Core.ViewModels;

namespace TraysFuneral.Core.Tests;

/// <summary>The hub's quick tools, pins, search and clicks on an app's own icon.</summary>
public class HubViewModelTests
{
    private readonly FakeTrayIconSource _icons = new();
    private readonly FakeProcessHost _host = new();
    private readonly FakeTrayIconInvoker _invoker = new();
    private readonly FakeNotifyIconStore _records = new();
    private readonly FakeKeepAwake _keepAwake = new();
    private readonly FakeSystemLauncher _launcher = new();
    private readonly FakeSettingsFile _file = new();
    private readonly SettingsService _settings;
    private readonly TrayAppsViewModel _hub;
    private int _dismissed;

    public HubViewModelTests()
    {
        _settings = new SettingsService(_file);
        var services = new HubServices(_settings, new ShowAllIconsService(_records, _settings), new KeepAwakeService(_keepAwake), _launcher);
        var tray = new TrayAppService(_icons, _host, TestSystem.Guard, invoker: _invoker);
        _hub = new TrayAppsViewModel(tray, new FakeDialogService(), new FakeLocalizer(), new FakeShellService(), services);
        _hub.DismissRequested += (_, _) => _dismissed++;
    }

    private async Task LoadAsync(params string[] names)
    {
        for (var i = 0; i < names.Length; i++)
        {
            _host.Add(2000 + i, names[i]);
            _icons.Icons.Add(new TrayIcon(2000 + i, names[i]));
        }

        await _hub.RefreshCommand.ExecuteAsync(null);
    }

    private QuickToolItem Tool(QuickToolId id) => _hub.Tools.Single(t => t.Id == id);

    [Fact]
    public void Shows_the_eight_quick_tools_in_order()
        => Assert.Equal(Enum.GetValues<QuickToolId>(), _hub.Tools.Select(t => t.Id));

    [Fact]
    public void A_hub_without_services_has_no_tools()
    {
        var bare = new TrayAppsViewModel(new TrayAppService(_icons, _host, TestSystem.Guard), new FakeDialogService(), new FakeLocalizer(), new FakeShellService());
        Assert.Empty(bare.Tools);
        Assert.False(bare.HasTools);
    }

    [Fact]
    public async Task Search_filters_tools_and_apps_together()
    {
        await LoadAsync("Discord", "Steam");

        _hub.FilterText = "ToolKeepAwake";

        Assert.Equal(QuickToolId.KeepAwake, Assert.Single(_hub.Tools).Id);
        Assert.Empty(_hub.Apps);

        _hub.FilterText = "steam";
        Assert.False(_hub.HasTools);
        Assert.Equal("Steam", Assert.Single(_hub.Apps).Name);
    }

    [Fact]
    public async Task Keep_awake_is_a_switch()
    {
        var tool = Tool(QuickToolId.KeepAwake);

        await _hub.RunToolCommand.ExecuteAsync(tool);
        Assert.True(_keepAwake.On);
        Assert.True(tool.IsOn);
        Assert.Equal("ToolKeepAwake, ToolStateOn", tool.AccessibleName);
        Assert.Equal("StatusKeepAwakeOn", _hub.StatusText);

        await _hub.RunToolCommand.ExecuteAsync(tool);
        Assert.False(_keepAwake.On);
        Assert.Equal(0, _dismissed);
    }

    [Fact]
    public async Task Show_all_icons_is_a_switch_that_writes_through_the_service()
    {
        _records.Add("1", @"C:\A\a.exe", "A", promoted: 0);

        await _hub.RunToolCommand.ExecuteAsync(Tool(QuickToolId.ShowAllIcons));

        Assert.True(Tool(QuickToolId.ShowAllIcons).IsOn);
        Assert.Equal(1, _records.Promoted("1"));
        Assert.Equal("StatusShowAllOn", _hub.StatusText);
    }

    [Fact]
    public async Task A_refused_show_all_stays_off_and_says_so()
    {
        _records.Add("1", @"C:\A\a.exe", "A", promoted: 0);
        _records.WritesDenied = true;

        await _hub.RunToolCommand.ExecuteAsync(Tool(QuickToolId.ShowAllIcons));

        Assert.False(Tool(QuickToolId.ShowAllIcons).IsOn);
        Assert.Equal("StatusShowAllFailed", _hub.StatusText);
    }

    [Theory]
    [InlineData(QuickToolId.VolumeMixer, SystemTool.VolumeMixer)]
    [InlineData(QuickToolId.Screenshot, SystemTool.Screenshot)]
    [InlineData(QuickToolId.ClipboardHistory, SystemTool.ClipboardHistory)]
    [InlineData(QuickToolId.TaskManager, SystemTool.TaskManager)]
    public async Task Windows_tools_close_the_flyout_first_then_open(QuickToolId id, SystemTool expected)
    {
        await _hub.RunToolCommand.ExecuteAsync(Tool(id));

        Assert.Equal(1, _dismissed);
        Assert.Equal(expected, Assert.Single(_launcher.Launched));
    }

    [Fact]
    public async Task A_tool_that_fails_to_open_says_so()
    {
        _launcher.Succeeds = false;

        await _hub.RunToolCommand.ExecuteAsync(Tool(QuickToolId.Screenshot));

        Assert.Equal("StatusLaunchFailed[ToolScreenshot]", _hub.StatusText);
    }

    [Theory]
    [InlineData(QuickToolId.StartupApps, ShellPage.Startup)]
    [InlineData(QuickToolId.Memory, ShellPage.Memory)]
    public async Task Page_tools_open_their_page(QuickToolId id, ShellPage expected)
    {
        ShellPage? requested = null;
        _hub.PageRequested += (_, page) => requested = page;

        await _hub.RunToolCommand.ExecuteAsync(Tool(id));

        Assert.Equal(expected, requested);
    }

    [Fact]
    public async Task Clicking_a_row_clicks_the_apps_own_icon_after_closing_the_flyout()
    {
        await LoadAsync("Discord");

        await _hub.OpenAppCommand.ExecuteAsync(_hub.Apps[0]);
        await _hub.OpenAppMenuCommand.ExecuteAsync(_hub.Apps[0]);

        Assert.Equal(2, _dismissed);
        Assert.Equal(new[] { TrayClick.Primary, TrayClick.Secondary }, _invoker.Clicks.Select(c => c.Click));
        Assert.All(_invoker.Clicks, c => Assert.Equal("Discord", c.Name));
    }

    [Fact]
    public async Task Clicking_a_stopped_row_starts_the_app_instead()
    {
        await LoadAsync("Discord");
        await _hub.EndAppCommand.ExecuteAsync(_hub.Apps[0]);

        await _hub.OpenAppCommand.ExecuteAsync(_hub.Apps[0]);

        Assert.Empty(_invoker.Clicks);
        Assert.True(_hub.Apps[0].IsRunning);
        Assert.Single(_host.StartedPaths);
    }

    [Fact]
    public async Task A_failed_click_says_so()
    {
        _invoker.Succeeds = false;
        await LoadAsync("Discord");

        await _hub.OpenAppCommand.ExecuteAsync(_hub.Apps[0]);

        Assert.Equal("StatusClickFailed[Discord]", _hub.StatusText);
    }

    [Fact]
    public async Task Enter_in_the_search_box_runs_the_first_tool_then_the_first_app()
    {
        await LoadAsync("Discord", "Steam");

        await _hub.RunFirstMatchAsync();
        Assert.Empty(_invoker.Clicks); // Empty search box: nothing.

        _hub.FilterText = "ToolTaskManager";
        await _hub.RunFirstMatchAsync();
        Assert.Equal(SystemTool.TaskManager, Assert.Single(_launcher.Launched));

        _hub.FilterText = "steam";
        await _hub.RunFirstMatchAsync();
        Assert.Equal("Steam", Assert.Single(_invoker.Clicks).Name);
    }

    [Fact]
    public async Task Pinning_moves_an_app_first_and_is_saved()
    {
        await LoadAsync("Discord", "Steam");

        _hub.TogglePinCommand.Execute(_hub.Apps[1]);

        Assert.Equal(new[] { "Steam", "Discord" }, _hub.Apps.Select(a => a.Name));
        Assert.True(_hub.Apps[0].IsPinned);
        Assert.Equal(@"C:\Program Files\Steam\Steam.exe", Assert.Single(new SettingsService(_file).Current.Pinned).ExePath);
        Assert.Equal("StatusPinned[Steam]", _hub.StatusText);
    }

    [Fact]
    public async Task A_pinned_app_that_is_not_in_the_tray_gets_a_row_that_starts_it()
    {
        _settings.Update(s => s.Pinned.Add(new PinnedApp(@"C:\Zoom\Zoom.exe", "Zoom")));
        await LoadAsync("Discord");

        var zoom = _hub.Apps[0];
        Assert.Equal("Zoom", zoom.Name);
        Assert.Equal(TrayAppState.NotInTray, zoom.State);
        Assert.True(zoom.CanStart);
        Assert.Equal("StatusTrayFound[1]", _hub.StatusText);

        await _hub.OpenAppCommand.ExecuteAsync(zoom);
        Assert.Equal(@"C:\Zoom\Zoom.exe", Assert.Single(_host.StartedPaths));
    }

    [Fact]
    public async Task Unpinning_an_app_that_is_not_in_the_tray_removes_its_row()
    {
        _settings.Update(s => s.Pinned.Add(new PinnedApp(@"C:\Zoom\Zoom.exe", "Zoom")));
        await LoadAsync("Discord");

        _hub.TogglePinCommand.Execute(_hub.Apps[0]);

        Assert.Equal("Discord", Assert.Single(_hub.Apps).Name);
        Assert.Empty(_settings.Current.Pinned);
    }

    [Fact]
    public async Task End_all_and_select_all_skip_icons_whose_program_is_unknown()
    {
        _icons.Icons.Add(new TrayIcon(0, "Mystery tool"));
        await LoadAsync("Discord");

        _hub.ToggleSelectAllCommand.Execute(null);
        await _hub.EndAllCommand.ExecuteAsync(null);

        Assert.False(_hub.Apps.Single(a => a.Name == "Mystery tool").IsSelected);
        Assert.Equal(2000, Assert.Single(_host.Killed).Pid);
    }

    [Fact]
    public void A_new_hub_shows_the_switch_states_already_on()
    {
        _settings.Update(s => s.ShowAllIcons = true);
        var services = new HubServices(_settings, new ShowAllIconsService(_records, _settings), new KeepAwakeService(_keepAwake), _launcher);

        var hub = new TrayAppsViewModel(new TrayAppService(_icons, _host, TestSystem.Guard), new FakeDialogService(), new FakeLocalizer(), new FakeShellService(), services);

        Assert.True(hub.Tools.Single(t => t.Id == QuickToolId.ShowAllIcons).IsOn);
        Assert.False(hub.Tools.Single(t => t.Id == QuickToolId.KeepAwake).IsOn);
    }
}
