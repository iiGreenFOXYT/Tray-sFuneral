using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using TraysFuneral.Helpers;
using TraysFuneral.ViewModels;
using Windows.Graphics;
using WinRT.Interop;

namespace TraysFuneral.Views;

public sealed partial class FlyoutPanel : Window
{
    private bool _dialogOpen;

    public FlyoutViewModel ViewModel { get; }
    public StartupViewModel StartupVm { get; }

    public FlyoutPanel()
    {
        InitializeComponent();

        ViewModel = new FlyoutViewModel { Confirm = ConfirmAsync };
        StartupVm = new StartupViewModel { Confirm = ConfirmAsync };

        RootGrid.DataContext = ViewModel;
        RootGrid.FlowDirection = Strings.FlowDirection;
        Title = Strings.Get("AppDisplayName");
        UpdateHeader();

        ViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FlyoutViewModel.ShowStartupPage))
                UpdateHeader();
        };

        Activated += OnActivated;

        ViewModel.RefreshCommand.Execute(null);
        StartupVm.RefreshCommand.Execute(null);

        ConfigureWindow();
    }

    private void UpdateHeader()
        => HeaderTextBlock.Text = Strings.Get(ViewModel.ShowStartupPage ? "HeaderStartup" : "AppDisplayName");

    private void ConfigureWindow()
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

        PositionNearTray(appWindow);
    }

    private static void PositionNearTray(AppWindow appWindow)
    {
        var workArea = DisplayArea.Primary.WorkArea;

        var x = workArea.X + workArea.Width - 400;
        var y = workArea.Y + workArea.Height - 540;

        if (x < workArea.X) x = workArea.X;
        if (y < workArea.Y) y = workArea.Y;

        appWindow.MoveAndResize(new RectInt32(x, y, 380, 520));
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            // A confirmation dialog lives inside this window, so it never deactivates it;
            // anything else taking focus closes the flyout, as the tray flyouts in Windows do.
            if (!_dialogOpen)
                Close();
            return;
        }

        // Keyboard shortcuts need focus inside the window.
        TrayListView.Focus(FocusState.Programmatic);
    }

    private void OnRefreshClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel.ShowStartupPage)
            StartupVm.RefreshCommand.Execute(null);
        else
            ViewModel.RefreshCommand.Execute(null);
    }

    private void OnSelectAllInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (_dialogOpen) return;
        args.Handled = true;

        if (ViewModel.ShowStartupPage)
            StartupVm.ToggleSelectAllCommand.Execute(null);
        else
            ViewModel.ToggleSelectAllCommand.Execute(null);
    }

    private void OnDeleteInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (_dialogOpen) return;
        args.Handled = true;

        // Both commands ask for confirmation before they change anything.
        if (ViewModel.ShowStartupPage)
            StartupVm.DisableSelectedCommand.Execute(null);
        else
            ViewModel.KillSelectedCommand.Execute(null);
    }

    private void OnEscapeInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        // Leave Esc to the dialog so it cancels the dialog, not the window.
        if (_dialogOpen) return;
        args.Handled = true;

        if (ViewModel.ShowStartupPage)
            ViewModel.CloseStartupCommand.Execute(null);
        else
            Close();
    }

    private async Task<bool> ConfirmAsync(ConfirmRequest request)
    {
        if (_dialogOpen) return false;
        _dialogOpen = true;

        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = RootGrid.XamlRoot,
                Style = Application.Current.Resources["DefaultContentDialogStyle"] as Style,
                FlowDirection = RootGrid.FlowDirection,
                Title = request.Title,
                Content = new ScrollViewer
                {
                    Content = new TextBlock { Text = request.Message, TextWrapping = TextWrapping.Wrap },
                },
                PrimaryButtonText = request.PrimaryButton,
                CloseButtonText = Strings.Get("DialogCancel"),
                // Enter cancels; ending apps or disabling startup needs a deliberate click.
                DefaultButton = ContentDialogButton.Close,
            };

            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
        finally
        {
            _dialogOpen = false;
        }
    }
}
