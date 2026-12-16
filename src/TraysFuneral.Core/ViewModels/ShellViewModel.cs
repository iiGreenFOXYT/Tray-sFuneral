using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Core.ViewModels;

/// <summary>
/// The flyout window: which page shows, its header, and what the keyboard shortcuts do.
/// </summary>
public sealed partial class ShellViewModel : ObservableObject
{
    private readonly IDialogService _dialogs;
    private readonly ILocalizer _text;
    private bool _memoryLoaded;

    /// <summary>
    /// Creates the view model. <paramref name="memory"/> and <paramref name="settings"/> are optional so that tests of
    /// the first two pages can leave them out; the app always passes them.
    /// </summary>
    public ShellViewModel(
        TrayAppsViewModel tray,
        StartupViewModel startup,
        IDialogService dialogs,
        ILocalizer text,
        MemoryViewModel? memory = null,
        SettingsViewModel? settings = null)
    {
        Tray = tray;
        Startup = startup;
        Memory = memory;
        Settings = settings;
        _dialogs = dialogs;
        _text = text;

        Tray.PageRequested += (_, page) => Navigate(page);
        Tray.DismissRequested += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Raised when the window should close.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Gets the hub page.</summary>
    public TrayAppsViewModel Tray { get; }

    /// <summary>Gets the startup page.</summary>
    public StartupViewModel Startup { get; }

    /// <summary>Gets the memory page, if the app has one.</summary>
    public MemoryViewModel? Memory { get; }

    /// <summary>Gets the settings page, if the app has one.</summary>
    public SettingsViewModel? Settings { get; }

    /// <summary>Gets the window title.</summary>
    public string Title => _text.Get("AppDisplayName");

    /// <summary>Gets the header for the page that shows.</summary>
    public string Header => _text.Get(CurrentPage switch
    {
        ShellPage.Startup => "HeaderStartup",
        ShellPage.Memory => "HeaderMemory",
        ShellPage.Settings => "HeaderSettings",
        _ => "AppDisplayName",
    });

    /// <summary>Gets or sets the page that shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Header))]
    [NotifyPropertyChangedFor(nameof(ShowTrayPage))]
    [NotifyPropertyChangedFor(nameof(ShowStartupPage))]
    [NotifyPropertyChangedFor(nameof(ShowMemoryPage))]
    [NotifyPropertyChangedFor(nameof(ShowSettingsPage))]
    [NotifyPropertyChangedFor(nameof(CanGoBack))]
    [NotifyPropertyChangedFor(nameof(CanRefresh))]
    public partial ShellPage CurrentPage { get; set; }

    /// <summary>Gets whether the hub shows.</summary>
    public bool ShowTrayPage => CurrentPage == ShellPage.Tray;

    /// <summary>Gets or sets whether the startup page shows instead of the hub.</summary>
    public bool ShowStartupPage
    {
        get => CurrentPage == ShellPage.Startup;
        set => CurrentPage = value ? ShellPage.Startup : ShellPage.Tray;
    }

    /// <summary>Gets whether the memory page shows.</summary>
    public bool ShowMemoryPage => CurrentPage == ShellPage.Memory;

    /// <summary>Gets whether the settings page shows.</summary>
    public bool ShowSettingsPage => CurrentPage == ShellPage.Settings;

    /// <summary>Gets whether the back button shows: on every page but the hub.</summary>
    public bool CanGoBack => CurrentPage != ShellPage.Tray;

    /// <summary>Gets whether the page that shows can be reloaded.</summary>
    public bool CanRefresh => CurrentPage != ShellPage.Settings;

    /// <summary>
    /// Gets whether the window may close when it loses focus. A confirmation dialog keeps it open,
    /// so the answer is never lost.
    /// </summary>
    public bool CanCloseOnDeactivate => !_dialogs.IsOpen;

    /// <summary>Loads the hub, the startup page and the settings.</summary>
    public Task InitializeAsync()
        => Task.WhenAll(
            Tray.RefreshCommand.ExecuteAsync(null),
            Startup.RefreshCommand.ExecuteAsync(null),
            Settings?.LoadAsync() ?? Task.CompletedTask);

    /// <summary>Ctrl+A: selects or clears every item on the page that shows.</summary>
    /// <returns>False when a dialog has the keyboard or the page has no selection.</returns>
    public bool HandleSelectAll()
    {
        if (_dialogs.IsOpen)
            return false;

        switch (CurrentPage)
        {
            case ShellPage.Tray:
                Tray.ToggleSelectAllCommand.Execute(null);
                return true;
            case ShellPage.Startup:
                Startup.ToggleSelectAllCommand.Execute(null);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Delete: ends the selected apps or disables the selected entries. Both ask first.</summary>
    /// <returns>False when a dialog has the keyboard or the page has no selection.</returns>
    public bool HandleDelete()
    {
        if (_dialogs.IsOpen)
            return false;

        switch (CurrentPage)
        {
            case ShellPage.Tray:
                Tray.EndSelectedCommand.Execute(null);
                return true;
            case ShellPage.Startup:
                Startup.DisableSelectedCommand.Execute(null);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Esc: clears the search box if it has text, otherwise goes back to the hub or closes the window.</summary>
    /// <returns>False when a dialog has the keyboard, so Esc cancels the dialog instead.</returns>
    public bool HandleEscape()
    {
        if (_dialogs.IsOpen)
            return false;

        var cleared = CurrentPage switch
        {
            ShellPage.Tray => Tray.ClearFilter(),
            ShellPage.Startup => Startup.ClearFilter(),
            _ => false,
        };
        if (cleared)
            return true;

        if (CurrentPage != ShellPage.Tray)
            CurrentPage = ShellPage.Tray;
        else
            CloseRequested?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>F5: reloads the page that shows.</summary>
    /// <returns>False when a dialog has the keyboard.</returns>
    public bool HandleRefresh()
    {
        if (_dialogs.IsOpen)
            return false;

        RefreshCommand.Execute(null);
        return true;
    }

    /// <summary>Shows a page. The memory page reads its list the first time it opens.</summary>
    public void Navigate(ShellPage page)
    {
        if (page == ShellPage.Memory && Memory is null || page == ShellPage.Settings && Settings is null)
            return;

        CurrentPage = page;
        if (page == ShellPage.Memory && !_memoryLoaded && Memory is not null)
        {
            _memoryLoaded = true;
            Memory.RefreshCommand.Execute(null);
        }
    }

    /// <summary>Shows the startup page.</summary>
    [RelayCommand]
    private void OpenStartup() => Navigate(ShellPage.Startup);

    /// <summary>Shows the settings page.</summary>
    [RelayCommand]
    private void OpenSettings() => Navigate(ShellPage.Settings);

    /// <summary>Goes back to the hub.</summary>
    [RelayCommand]
    private void CloseStartup() => CurrentPage = ShellPage.Tray;

    /// <summary>Goes back to the hub from any page.</summary>
    [RelayCommand]
    private void GoBack() => CurrentPage = ShellPage.Tray;

    /// <summary>Reloads the page that shows.</summary>
    [RelayCommand]
    private Task RefreshAsync() => CurrentPage switch
    {
        ShellPage.Startup => Startup.RefreshCommand.ExecuteAsync(null),
        ShellPage.Memory when Memory is not null => Memory.RefreshCommand.ExecuteAsync(null),
        ShellPage.Settings => Task.CompletedTask,
        _ => Tray.RefreshCommand.ExecuteAsync(null),
    };
}
