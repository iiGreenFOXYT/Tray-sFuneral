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

    /// <summary>Creates the view model.</summary>
    public ShellViewModel(TrayAppsViewModel tray, StartupViewModel startup, IDialogService dialogs, ILocalizer text)
    {
        Tray = tray;
        Startup = startup;
        _dialogs = dialogs;
        _text = text;
    }

    /// <summary>Raised when the window should close.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Gets the tray page.</summary>
    public TrayAppsViewModel Tray { get; }

    /// <summary>Gets the startup page.</summary>
    public StartupViewModel Startup { get; }

    /// <summary>Gets the window title.</summary>
    public string Title => _text.Get("AppDisplayName");

    /// <summary>Gets the header for the page that shows.</summary>
    public string Header => _text.Get(ShowStartupPage ? "HeaderStartup" : "AppDisplayName");

    /// <summary>Gets or sets whether the startup page shows instead of the tray page.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Header))]
    [NotifyPropertyChangedFor(nameof(ShowTrayPage))]
    public partial bool ShowStartupPage { get; set; }

    /// <summary>Gets whether the tray page shows. Always the opposite of <see cref="ShowStartupPage"/>.</summary>
    public bool ShowTrayPage => !ShowStartupPage;

    /// <summary>
    /// Gets whether the window may close when it loses focus. A confirmation dialog keeps it open,
    /// so the answer is never lost.
    /// </summary>
    public bool CanCloseOnDeactivate => !_dialogs.IsOpen;

    /// <summary>Loads both pages.</summary>
    public Task InitializeAsync()
        => Task.WhenAll(Tray.RefreshCommand.ExecuteAsync(null), Startup.RefreshCommand.ExecuteAsync(null));

    /// <summary>Ctrl+A: selects or clears every item on the page that shows.</summary>
    /// <returns>False when a dialog has the keyboard.</returns>
    public bool HandleSelectAll()
    {
        if (_dialogs.IsOpen)
            return false;

        if (ShowStartupPage)
            Startup.ToggleSelectAllCommand.Execute(null);
        else
            Tray.ToggleSelectAllCommand.Execute(null);
        return true;
    }

    /// <summary>Delete: ends the selected apps or disables the selected entries. Both ask first.</summary>
    /// <returns>False when a dialog has the keyboard.</returns>
    public bool HandleDelete()
    {
        if (_dialogs.IsOpen)
            return false;

        if (ShowStartupPage)
            Startup.DisableSelectedCommand.Execute(null);
        else
            Tray.EndSelectedCommand.Execute(null);
        return true;
    }

    /// <summary>Esc: clears the search box if it has text, otherwise goes back from the startup page or closes the window.</summary>
    /// <returns>False when a dialog has the keyboard, so Esc cancels the dialog instead.</returns>
    public bool HandleEscape()
    {
        if (_dialogs.IsOpen)
            return false;

        if (ShowStartupPage ? Startup.ClearFilter() : Tray.ClearFilter())
            return true;

        if (ShowStartupPage)
            ShowStartupPage = false;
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

    /// <summary>Shows the startup page.</summary>
    [RelayCommand]
    private void OpenStartup() => ShowStartupPage = true;

    /// <summary>Goes back to the tray page.</summary>
    [RelayCommand]
    private void CloseStartup() => ShowStartupPage = false;

    /// <summary>Reloads the page that shows.</summary>
    [RelayCommand]
    private Task RefreshAsync()
        => ShowStartupPage ? Startup.RefreshCommand.ExecuteAsync(null) : Tray.RefreshCommand.ExecuteAsync(null);
}
