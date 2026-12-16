using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;

namespace TraysFuneral.Core.ViewModels;

/// <summary>
/// The settings page: the shortcut that opens the hub (checked for conflicts before it is saved), "Show all icons",
/// starting with Windows, updates, and the log folder.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly HotkeyService _hotkeys;
    private readonly ShowAllIconsService _showAll;
    private readonly ISelfStartup _selfStartup;
    private readonly ISystemLauncher _launcher;
    private readonly ILocalizer _text;
    private bool _loading;

    /// <summary>Creates the view model.</summary>
    public SettingsViewModel(
        HotkeyService hotkeys,
        ShowAllIconsService showAll,
        ISelfStartup selfStartup,
        ISystemLauncher launcher,
        ILocalizer text,
        UpdatesViewModel? updates = null)
    {
        Updates = updates;
        _hotkeys = hotkeys;
        _showAll = showAll;
        _selfStartup = selfStartup;
        _launcher = launcher;
        _text = text;
        HotkeyStatus = "";
        StartupNote = "";
        ShowAllNote = "";
    }

    /// <summary>Gets the Updates section, if the app has one.</summary>
    public UpdatesViewModel? Updates { get; }

    /// <summary>Gets the keys the key box offers.</summary>
    public IReadOnlyList<string> Keys => Hotkey.Keys;

    /// <summary>Gets or sets whether the shortcut uses the Windows key.</summary>
    [ObservableProperty]
    public partial bool UseWindowsKey { get; set; }

    /// <summary>Gets or sets whether the shortcut uses Ctrl.</summary>
    [ObservableProperty]
    public partial bool UseControl { get; set; }

    /// <summary>Gets or sets whether the shortcut uses Alt.</summary>
    [ObservableProperty]
    public partial bool UseAlt { get; set; }

    /// <summary>Gets or sets whether the shortcut uses Shift.</summary>
    [ObservableProperty]
    public partial bool UseShift { get; set; }

    /// <summary>Gets or sets the index of the shortcut's key in <see cref="Keys"/>.</summary>
    [ObservableProperty]
    public partial int KeyIndex { get; set; }

    /// <summary>Gets the line under the shortcut: what is in use, or why a change did not happen.</summary>
    [ObservableProperty]
    public partial string HotkeyStatus { get; private set; }

    /// <summary>Gets or sets whether every app's icon shows on the taskbar.</summary>
    [ObservableProperty]
    public partial bool ShowAllIcons { get; set; }

    /// <summary>Gets the line under "Show all icons" that says what it changes in Windows.</summary>
    [ObservableProperty]
    public partial string ShowAllNote { get; private set; }

    /// <summary>Gets or sets whether Tray's Funeral starts when you sign in.</summary>
    [ObservableProperty]
    public partial bool StartWithWindows { get; set; }

    /// <summary>Gets whether starting with Windows can be changed here.</summary>
    [ObservableProperty]
    public partial bool CanChangeStartup { get; private set; }

    /// <summary>Gets the line under "Start with Windows" when it cannot be changed here.</summary>
    [ObservableProperty]
    public partial string StartupNote { get; private set; }

    /// <summary>Gets the work started by the last switch change, so tests can wait for it.</summary>
    internal Task Pending { get; private set; } = Task.CompletedTask;

    /// <summary>Reads the current settings into the page.</summary>
    public async Task LoadAsync()
    {
        _loading = true;
        try
        {
            var shown = _hotkeys.Current ?? _hotkeys.Blocked ?? _hotkeys.Saved ?? Hotkey.Default;
            UseWindowsKey = shown.Modifiers.HasFlag(HotkeyModifiers.Windows);
            UseControl = shown.Modifiers.HasFlag(HotkeyModifiers.Control);
            UseAlt = shown.Modifiers.HasFlag(HotkeyModifiers.Alt);
            UseShift = shown.Modifiers.HasFlag(HotkeyModifiers.Shift);
            KeyIndex = Math.Max(0, Keys.ToList().IndexOf(shown.Key));
            HotkeyStatus = DescribeHotkey();

            ShowAllIcons = _showAll.IsOn;
            ShowAllNote = _text.Get(_showAll.UsesPerIconSettings ? "ShowAllNoteWindows11" : "ShowAllNoteWindows10");

            ApplyStartupState(await _selfStartup.GetStateAsync());
        }
        finally
        {
            _loading = false;
        }
    }

    partial void OnShowAllIconsChanged(bool value)
    {
        if (!_loading)
            Pending = SetShowAllAsync(value);
    }

    partial void OnStartWithWindowsChanged(bool value)
    {
        if (!_loading)
            Pending = SetStartupAsync(value);
    }

    /// <summary>Registers the shortcut built from the boxes, if no other app has it, and saves it.</summary>
    [RelayCommand]
    private void ApplyHotkey()
    {
        var modifiers = (UseWindowsKey ? HotkeyModifiers.Windows : 0) | (UseControl ? HotkeyModifiers.Control : 0)
                        | (UseAlt ? HotkeyModifiers.Alt : 0) | (UseShift ? HotkeyModifiers.Shift : 0);
        var hotkey = new Hotkey(modifiers, Keys[Math.Clamp(KeyIndex, 0, Keys.Count - 1)]);

        HotkeyStatus = _hotkeys.Change(hotkey) switch
        {
            HotkeyChange.Invalid => _text.Get("HotkeyInvalid"),
            HotkeyChange.Conflict => _text.Format("HotkeyConflict", hotkey),
            _ => DescribeHotkey(),
        };
    }

    /// <summary>Turns the shortcut off.</summary>
    [RelayCommand]
    private void RemoveHotkey()
    {
        _hotkeys.Change(null);
        HotkeyStatus = DescribeHotkey();
    }

    /// <summary>Opens Settings, Taskbar, where Windows lists every icon of the notification area.</summary>
    [RelayCommand]
    private Task OpenTaskbarSettingsAsync() => Task.Run(() => _launcher.Launch(SystemTool.TaskbarSettings));

    /// <summary>Opens the folder with the app's log and crash reports, for a bug report.</summary>
    [RelayCommand]
    private Task OpenLogFolderAsync() => Task.Run(() => _launcher.Launch(SystemTool.LogFolder));

    private async Task SetShowAllAsync(bool value)
    {
        if (!await _showAll.SetAsync(value))
        {
            _loading = true;
            ShowAllIcons = _showAll.IsOn;
            _loading = false;
            ShowAllNote = _text.Get("StatusShowAllFailed");
        }
    }

    private async Task SetStartupAsync(bool value)
    {
        var state = await _selfStartup.SetAsync(value);
        _loading = true;
        try
        {
            ApplyStartupState(state);
        }
        finally
        {
            _loading = false;
        }
    }

    private void ApplyStartupState(SelfStartupState state)
    {
        StartWithWindows = state == SelfStartupState.Enabled;
        CanChangeStartup = state is SelfStartupState.Enabled or SelfStartupState.Disabled;
        StartupNote = state switch
        {
            SelfStartupState.DisabledByUser => _text.Get("StartupNoteBlocked"),
            SelfStartupState.Unavailable => _text.Get("StartupNoteUnavailable"),
            _ => "",
        };
    }

    private string DescribeHotkey()
    {
        if (_hotkeys.Current is { } current)
            return _text.Format("HotkeyInUse", current);
        if (_hotkeys.Blocked is { } blocked)
            return _text.Format("HotkeyConflict", blocked);
        return _text.Get("HotkeyOff");
    }
}
