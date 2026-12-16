using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.Tests.Fakes;
using TraysFuneral.Core.ViewModels;

namespace TraysFuneral.Core.Tests;

public class SettingsViewModelTests
{
    private readonly FakeHotkeyRegistrar _registrar = new();
    private readonly FakeNotifyIconStore _records = new();
    private readonly FakeSelfStartup _startup = new();
    private readonly FakeSystemLauncher _launcher = new();
    private readonly SettingsService _settings = new(new FakeSettingsFile());
    private readonly HotkeyService _hotkeys;
    private readonly ShowAllIconsService _showAll;
    private readonly SettingsViewModel _viewModel;

    public SettingsViewModelTests()
    {
        _hotkeys = new HotkeyService(_registrar, _settings);
        _showAll = new ShowAllIconsService(_records, _settings);
        _viewModel = new SettingsViewModel(_hotkeys, _showAll, _startup, _launcher, new FakeLocalizer());
        _records.Add("1", @"C:\A\a.exe", "A", promoted: 0);
    }

    [Fact]
    public async Task Loads_the_shortcut_in_use_into_the_boxes()
    {
        _hotkeys.RegisterSaved();

        await _viewModel.LoadAsync();

        Assert.True(_viewModel.UseWindowsKey);
        Assert.True(_viewModel.UseAlt);
        Assert.False(_viewModel.UseControl);
        Assert.Equal("A", _viewModel.Keys[_viewModel.KeyIndex]);
        Assert.Equal("HotkeyInUse[Win+Alt+A]", _viewModel.HotkeyStatus);
        Assert.Equal("ShowAllNoteWindows11", _viewModel.ShowAllNote);
    }

    [Fact]
    public async Task A_blocked_shortcut_is_explained()
    {
        _registrar.Taken.Add(Hotkey.Default);
        _hotkeys.RegisterSaved();

        await _viewModel.LoadAsync();

        Assert.Equal("HotkeyConflict[Win+Alt+A]", _viewModel.HotkeyStatus);
    }

    [Fact]
    public async Task Applying_a_taken_shortcut_says_so_and_keeps_the_old_one()
    {
        _hotkeys.RegisterSaved();
        await _viewModel.LoadAsync();
        _registrar.Taken.Add(new Hotkey(HotkeyModifiers.Windows | HotkeyModifiers.Alt, "R"));

        _viewModel.KeyIndex = Hotkey.Keys.ToList().IndexOf("R");
        _viewModel.ApplyHotkeyCommand.Execute(null);

        Assert.Equal("HotkeyConflict[Win+Alt+R]", _viewModel.HotkeyStatus);
        Assert.Equal(Hotkey.Default, _registrar.Registered);
    }

    [Fact]
    public async Task Applying_without_Windows_Ctrl_or_Alt_is_refused()
    {
        await _viewModel.LoadAsync();
        _viewModel.UseWindowsKey = false;
        _viewModel.UseAlt = false;
        _viewModel.UseShift = true;

        _viewModel.ApplyHotkeyCommand.Execute(null);

        Assert.Equal("HotkeyInvalid", _viewModel.HotkeyStatus);
    }

    [Fact]
    public async Task Removing_the_shortcut_turns_it_off()
    {
        _hotkeys.RegisterSaved();
        await _viewModel.LoadAsync();

        _viewModel.RemoveHotkeyCommand.Execute(null);

        Assert.Null(_registrar.Registered);
        Assert.Equal("HotkeyOff", _viewModel.HotkeyStatus);
    }

    [Fact]
    public async Task The_show_all_switch_writes_through_the_service_but_loading_does_not()
    {
        _settings.Update(s => s.ShowAllIcons = false);
        await _viewModel.LoadAsync();
        Assert.Equal(0, _records.Promoted("1"));

        _viewModel.ShowAllIcons = true;
        await _viewModel.Pending;

        Assert.Equal(1, _records.Promoted("1"));
        Assert.True(_showAll.IsOn);
    }

    [Fact]
    public async Task Start_with_Windows_follows_what_Windows_reports()
    {
        await _viewModel.LoadAsync();
        Assert.True(_viewModel.CanChangeStartup);

        _viewModel.StartWithWindows = true;
        await _viewModel.Pending;

        Assert.Equal(SelfStartupState.Enabled, _startup.State);
        Assert.True(_viewModel.StartWithWindows);
    }

    [Fact]
    public async Task Start_with_Windows_turned_off_in_Task_Manager_cannot_be_changed_here()
    {
        _startup.State = SelfStartupState.DisabledByUser;

        await _viewModel.LoadAsync();

        Assert.False(_viewModel.CanChangeStartup);
        Assert.False(_viewModel.StartWithWindows);
        Assert.Equal("StartupNoteBlocked", _viewModel.StartupNote);
    }

    [Fact]
    public async Task Opens_the_Windows_taskbar_settings()
    {
        await _viewModel.OpenTaskbarSettingsCommand.ExecuteAsync(null);

        Assert.Equal(SystemTool.TaskbarSettings, Assert.Single(_launcher.Launched));
    }
}
