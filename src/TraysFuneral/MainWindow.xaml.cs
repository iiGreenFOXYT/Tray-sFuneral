using CommunityToolkit.Mvvm.Input;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using TraysFuneral.Platform;
using TraysFuneral.Views;
using Windows.Graphics;
using WinRT.Interop;

namespace TraysFuneral;

/// <summary>
/// A hidden window that owns the notification area icon and the global shortcut, and opens the flyout.
/// </summary>
public sealed partial class MainWindow : Window
{
    /// <summary>A click this soon after the flyout closed is the same click that closed it.</summary>
    private static readonly TimeSpan ReopenGuard = TimeSpan.FromMilliseconds(400);

    private readonly AppServices _services;
    private readonly Win32HotkeyRegistrar _hotkeys;
    private readonly CancellationTokenSource _stopping = new();
    private FlyoutPanel? _flyoutPanel;
    private DateTime _lastCloseTime = DateTime.MinValue;

    /// <summary>Creates the window and its tray icon. <paramref name="instance"/> brings later starts to this copy.</summary>
    internal MainWindow(AppServices services, SingleInstance? instance)
    {
        _services = services;
        InitializeComponent();

        // This window is never shown, so create the tray icon explicitly.
        TrayIcon.ForceCreate(enablesEfficiencyMode: false);
        HideFromUser();

        // The shortcut's messages come to this window, on the UI thread.
        _hotkeys = new Win32HotkeyRegistrar(WindowNative.GetWindowHandle(this));
        services.UseHotkeys(_hotkeys);
        services.Hotkeys!.Pressed += (_, _) => ToggleFlyout();
        UpdateTooltip();

        // Icons that appeared while the app was not running are promoted now, if "Show all icons" is on.
        _ = Task.Run(services.ShowAllIcons.PromoteNewIcons);

        // Another start of the app opens this copy's flyout instead.
        instance?.OnShowRequested(() => DispatcherQueue.TryEnqueue(ShowFlyout));

        // Quiet update checks: the first a little after start-up, then once a day. "Restart to update" exits through
        // Exit, so the tray icon and the shortcut go away cleanly before the update runs.
        services.Updates.ExitRequested += (_, _) => DispatcherQueue.TryEnqueue(Exit);
        _ = Task.Run(() => services.Updates.RunScheduleAsync(_stopping.Token));
    }

    /// <summary>The tray icon's tooltip names the shortcut, when one is registered.</summary>
    private void UpdateTooltip()
        => TrayIcon.ToolTipText = _services.Hotkeys?.Current is { } hotkey
            ? _services.Text.Format("TrayIconTooltipShortcut", hotkey)
            : _services.Text.Get("AppDisplayName");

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
    [RelayCommand]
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
            UpdateTooltip(); // The shortcut may have changed on the settings page.
        };
        _flyoutPanel.Activate();
    }

    [RelayCommand]
    private void Exit()
    {
        AppLog.Info("Exiting.");
        _stopping.Cancel();
        _services.KeepAwake.Set(false);
        _hotkeys.Dispose();
        TrayIcon.Dispose();
        Application.Current.Exit();
    }
}
