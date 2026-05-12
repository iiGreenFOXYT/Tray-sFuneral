using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using TraysFuneral.ViewModels;
using Windows.Graphics;
using WinRT.Interop;

namespace TraysFuneral.Views;

public sealed partial class FlyoutPanel : Window
{
    public FlyoutViewModel ViewModel { get; }
    public StartupViewModel StartupVm { get; }

    public FlyoutPanel()
    {
        InitializeComponent();

        ViewModel = new FlyoutViewModel();
        StartupVm = new StartupViewModel();

        RootGrid.DataContext = ViewModel;

        ViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FlyoutViewModel.ShowStartupPage))
            {
                HeaderTextBlock.Text = ViewModel.ShowStartupPage ? "Startup Apps" : "Tray'sFuneral";
            }
        };

        StartupVm.NavigateBackRequested += () => ViewModel.ShowStartupPage = false;
        Deactivated += OnDeactivated;

        ViewModel.RefreshCommand.Execute(null);
        StartupVm.RefreshCommand.Execute(null);

        ConfigureWindow();
    }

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

        Width = 380;
        Height = 520;

        PositionNearTray(appWindow);
    }

    private static void PositionNearTray(AppWindow appWindow)
    {
        var displayArea = DisplayArea.Primary;
        var workArea = displayArea.WorkArea;

        var x = workArea.Right - 400;
        var y = workArea.Bottom - 540;

        if (x < workArea.X) x = workArea.X;
        if (y < workArea.Y) y = workArea.Y;

        appWindow.MoveAndResize(new RectInt32(x, y, 380, 520));
    }

    private void OnDeactivated(object? sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            Close();
        }
    }
}
