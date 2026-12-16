using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using TraysFuneral.Platform;
using TraysFuneral.Views;
using Windows.Graphics;
using WinRT.Interop;

namespace TraysFuneral;

/// <summary>
/// A hidden window that owns the notification area icon and opens the flyout.
/// </summary>
public sealed partial class MainWindow : Window
{
    /// <summary>A click this soon after the flyout closed is the same click that closed it.</summary>
    private static readonly TimeSpan ReopenGuard = TimeSpan.FromMilliseconds(400);

    private readonly AppServices _services;
    private FlyoutPanel? _flyoutPanel;
    private DateTime _lastCloseTime = DateTime.MinValue;

    /// <summary>Creates the window and its tray icon.</summary>
    public MainWindow(AppServices services)
    {
        _services = services;
        InitializeComponent();
        TrayIcon.ToolTipText = services.Text.Get("AppDisplayName");

        // This window is never shown, so create the tray icon explicitly.
        TrayIcon.ForceCreate(enablesEfficiencyMode: false);
        HideFromUser();
    }

    private void HideFromUser()
    {
        var hWnd = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
        var appWindow = AppWindow.GetFromWindowId(windowId);
        appWindow.IsShownInSwitchers = false;

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
            presenter.IsResizable = false;
            presenter.SetBorderAndTitleBar(false, false);
        }

        appWindow.MoveAndResize(new RectInt32(-32000, -32000, 0, 0));
    }

    [RelayCommand]
    private void ToggleFlyout()
    {
        if (_flyoutPanel is not null)
        {
            var panel = _flyoutPanel;
            _flyoutPanel = null;
            panel.Close();
        }
        else if (DateTime.UtcNow - _lastCloseTime > ReopenGuard)
        {
            ShowFlyout();
        }
    }

    /// <summary>Opens the flyout, unless it is already open.</summary>
    public void ShowFlyout()
    {
        if (_flyoutPanel is not null)
            return;

        var dialogs = new ContentDialogService(_services.Text);
        _flyoutPanel = new FlyoutPanel(_services.CreateShell(dialogs), dialogs);
        _flyoutPanel.Closed += (_, _) =>
        {
            _lastCloseTime = DateTime.UtcNow;
            _flyoutPanel = null;
        };
        _flyoutPanel.Activate();
    }

    private void OnShowClick(object? sender, RoutedEventArgs e)
    {
        ShowFlyout();
    }

    private void OnExitClick(object? sender, RoutedEventArgs e)
    {
        TrayIcon.Dispose();
        Application.Current.Exit();
    }
}
