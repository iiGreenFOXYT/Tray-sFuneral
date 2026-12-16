using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using TraysFuneral.Helpers;
using TraysFuneral.Views;
using Windows.Graphics;
using WinRT.Interop;

namespace TraysFuneral;

public sealed partial class MainWindow : Window
{
    private FlyoutPanel? _flyoutPanel;
    private DateTime _lastCloseTime = DateTime.MinValue;

    public MainWindow()
    {
        InitializeComponent();
        TrayIcon.ToolTipText = Strings.Get("AppDisplayName");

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
        else if ((DateTime.UtcNow - _lastCloseTime).TotalMilliseconds > 400)
        {
            ShowFlyout();
        }
    }

    public void ShowFlyout()
    {
        if (_flyoutPanel is not null) return;

        _flyoutPanel = new FlyoutPanel();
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
