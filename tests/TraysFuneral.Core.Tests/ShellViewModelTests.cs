using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;
using TraysFuneral.Core.ViewModels;

namespace TraysFuneral.Core.Tests;

public class ShellViewModelTests
{
    private readonly FakeTrayIconSource _icons = new();
    private readonly FakeProcessHost _host = new();
    private readonly FakeStartupStore _store = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly ShellViewModel _shell;

    public ShellViewModelTests()
    {
        var text = new FakeLocalizer();
        _shell = new ShellViewModel(
            new TrayAppsViewModel(new TrayAppService(_icons, _host, TestSystem.Guard), _dialogs, text, new FakeShellService()),
            new StartupViewModel(new StartupService(_store, TestSystem.Guard, text), _dialogs, text, new FakeShellService()),
            _dialogs,
            text);

        _host.Add(2000, "Discord");
        _icons.Icons.Add(new TrayIcon(2000, "Discord"));
        _store.Run[StartupScope.CurrentUser].Add(new StartupValue("Steam", @"C:\Program Files\Steam\steam.exe"));
    }

    [Fact]
    public async Task Initialize_loads_both_pages()
    {
        await _shell.InitializeAsync();

        Assert.Single(_shell.Tray.Apps);
        Assert.Single(_shell.Startup.Entries);
    }

    [Fact]
    public void The_header_and_visible_page_follow_the_page()
    {
        var changed = new List<string?>();
        _shell.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Assert.Equal("AppDisplayName", _shell.Header);
        Assert.True(_shell.ShowTrayPage);
        _shell.OpenStartupCommand.Execute(null);
        Assert.Equal("HeaderStartup", _shell.Header);
        Assert.False(_shell.ShowTrayPage);
        Assert.Contains(nameof(ShellViewModel.Header), changed);
        Assert.Contains(nameof(ShellViewModel.ShowTrayPage), changed);

        _shell.CloseStartupCommand.Execute(null);
        Assert.Equal("AppDisplayName", _shell.Header);
    }

    [Fact]
    public async Task Select_all_acts_on_the_page_that_shows()
    {
        await _shell.InitializeAsync();

        Assert.True(_shell.HandleSelectAll());
        Assert.True(_shell.Tray.Apps[0].IsSelected);
        Assert.False(_shell.Startup.Entries[0].IsSelected);

        _shell.ShowStartupPage = true;
        Assert.True(_shell.HandleSelectAll());
        Assert.True(_shell.Startup.Entries[0].IsSelected);
    }

    [Fact]
    public async Task Delete_asks_before_ending_the_selection()
    {
        await _shell.InitializeAsync();
        _shell.Tray.Apps[0].IsSelected = true;
        _dialogs.Answer = false;

        Assert.True(_shell.HandleDelete());

        Assert.Equal("ConfirmEndTitle", Assert.Single(_dialogs.Requests).Title);
        Assert.Empty(_host.Killed);
    }

    [Fact]
    public void Escape_goes_back_then_closes()
    {
        var closed = 0;
        _shell.CloseRequested += (_, _) => closed++;
        _shell.ShowStartupPage = true;

        Assert.True(_shell.HandleEscape());
        Assert.False(_shell.ShowStartupPage);
        Assert.Equal(0, closed);

        Assert.True(_shell.HandleEscape());
        Assert.Equal(1, closed);
    }

    [Fact]
    public async Task Esc_clears_the_search_box_before_anything_else()
    {
        await _shell.InitializeAsync();
        var closed = 0;
        _shell.CloseRequested += (_, _) => closed++;
        _shell.Tray.FilterText = "disc";

        Assert.True(_shell.HandleEscape());
        Assert.Equal("", _shell.Tray.FilterText);
        Assert.Equal(0, closed);

        _shell.OpenStartupCommand.Execute(null);
        _shell.Startup.FilterText = "steam";
        Assert.True(_shell.HandleEscape());
        Assert.Equal("", _shell.Startup.FilterText);
        Assert.True(_shell.ShowStartupPage);
    }

    [Fact]
    public async Task F5_reloads_the_page_that_shows()
    {
        await _shell.InitializeAsync();
        _host.Add(2001, "Steam");
        _icons.Icons.Add(new TrayIcon(2001, "Steam"));

        Assert.True(_shell.HandleRefresh());
        await Task.Delay(50);

        Assert.Equal(2, _shell.Tray.Apps.Count);
        _dialogs.IsOpen = true;
        Assert.False(_shell.HandleRefresh());
    }

    [Fact]
    public async Task Shortcuts_stay_idle_while_a_dialog_is_open()
    {
        await _shell.InitializeAsync();
        var closed = false;
        _shell.CloseRequested += (_, _) => closed = true;
        _dialogs.IsOpen = true;

        Assert.False(_shell.HandleSelectAll());
        Assert.False(_shell.HandleDelete());
        Assert.False(_shell.HandleEscape());
        Assert.False(_shell.CanCloseOnDeactivate);
        Assert.False(_shell.Tray.Apps[0].IsSelected);
        Assert.Empty(_dialogs.Requests);
        Assert.False(closed);
    }

    [Fact]
    public async Task Refresh_reloads_only_the_page_that_shows()
    {
        await _shell.InitializeAsync();
        _host.Add(2001, "Steam");
        _icons.Icons.Add(new TrayIcon(2001, "Steam"));
        _store.Run[StartupScope.CurrentUser].Add(new StartupValue("Notes", @"C:\Tools\notes.exe"));

        _shell.ShowStartupPage = true;
        await _shell.RefreshCommand.ExecuteAsync(null);

        Assert.Single(_shell.Tray.Apps);
        Assert.Equal(2, _shell.Startup.Entries.Count);
    }
}

/// <summary>The memory and settings pages, and the hub closing the flyout before it clicks an icon.</summary>
public class ShellNavigationTests
{
    private readonly FakeProcessHost _host = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly ShellViewModel _shell;

    public ShellNavigationTests()
    {
        var text = new FakeLocalizer();
        var settings = new SettingsService(new FakeSettingsFile());
        var records = new FakeNotifyIconStore();
        var hub = new HubServices(settings, new ShowAllIconsService(records, settings), new KeepAwakeService(new FakeKeepAwake()), new FakeSystemLauncher());
        _shell = new ShellViewModel(
            new TrayAppsViewModel(new TrayAppService(new FakeTrayIconSource(), _host, TestSystem.Guard), _dialogs, text, new FakeShellService(), hub),
            new StartupViewModel(new StartupService(new FakeStartupStore(), TestSystem.Guard, text), _dialogs, text, new FakeShellService()),
            _dialogs,
            text,
            new MemoryViewModel(new MemoryService(_host, TestSystem.Guard), _dialogs, text, new FakeShellService()),
            new SettingsViewModel(new HotkeyService(new FakeHotkeyRegistrar(), settings), new ShowAllIconsService(records, settings), new FakeSelfStartup(), new FakeSystemLauncher(), text));
        _host.Add(2000, "steam", memory: 100);
    }

    [Fact]
    public async Task The_memory_tool_opens_the_memory_page_and_reads_it_once()
    {
        await _shell.Tray.RunToolCommand.ExecuteAsync(_shell.Tray.Tools.Single(t => t.Id == QuickToolId.Memory));
        await (_shell.Memory!.RefreshCommand.ExecutionTask ?? Task.CompletedTask);

        Assert.True(_shell.ShowMemoryPage);
        Assert.True(_shell.CanGoBack);
        Assert.Equal("HeaderMemory", _shell.Header);
        Assert.Equal("steam", Assert.Single(_shell.Memory!.Groups).Name);
    }

    [Fact]
    public void Esc_on_the_settings_page_goes_back_to_the_hub()
    {
        _shell.OpenSettingsCommand.Execute(null);
        Assert.True(_shell.ShowSettingsPage);
        Assert.False(_shell.CanRefresh);
        Assert.False(_shell.HandleSelectAll());

        Assert.True(_shell.HandleEscape());

        Assert.True(_shell.ShowTrayPage);
        Assert.False(_shell.CanGoBack);
    }

    [Fact]
    public async Task A_Windows_tool_closes_the_flyout()
    {
        var closed = 0;
        _shell.CloseRequested += (_, _) => closed++;

        await _shell.Tray.RunToolCommand.ExecuteAsync(_shell.Tray.Tools.Single(t => t.Id == QuickToolId.VolumeMixer));

        Assert.Equal(1, closed);
    }
}
