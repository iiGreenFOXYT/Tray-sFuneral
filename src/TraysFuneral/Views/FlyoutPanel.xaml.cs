using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using TraysFuneral.Core.ViewModels;
using TraysFuneral.Platform;
using Windows.Graphics;
using WinRT.Interop;

namespace TraysFuneral.Views;

/// <summary>
/// The flyout above the notification area. Only wiring lives here; behaviour is in <see cref="ShellViewModel"/>.
/// </summary>
public sealed partial class FlyoutPanel : Window
{
    private const int PanelWidth = 380;
    private const int PanelHeight = 520;
    private const int EdgeMargin = 20;

    /// <summary>Creates the flyout for <paramref name="viewModel"/>; <paramref name="dialogs"/> shows its confirmations.</summary>
    public FlyoutPanel(ShellViewModel viewModel, ContentDialogService dialogs)
    {
        ViewModel = viewModel;
        InitializeComponent();

        RootGrid.DataContext = viewModel;
        RootGrid.FlowDirection = ResourceLocalizer.Default.FlowDirection;
        Title = viewModel.Title;
        dialogs.Attach(RootGrid);

        viewModel.CloseRequested += (_, _) => Close();
        RootGrid.Loaded += async (_, _) => await viewModel.InitializeAsync();
        Activated += OnActivated;

        ConfigureWindow();
    }

    /// <summary>Gets the view model the XAML binds to.</summary>
    public ShellViewModel ViewModel { get; }

    /// <summary>Gets or sets whether the window stays open when it loses focus. Only screenshots set it.</summary>
    internal bool StaysOpen { get; init; }

    private void ConfigureWindow()
    {
        var hWnd = WindowNative.GetWindowHandle(this);
        var appWindow = AppWindow.GetFromWindowId(Win32Interop.GetWindowIdFromWindow(hWnd));
        appWindow.IsShownInSwitchers = false;

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
            presenter.IsResizable = false;
            presenter.SetBorderAndTitleBar(false, false);
        }

        // Bottom corner of the primary display's work area, beside the notification area.
        var workArea = DisplayArea.Primary.WorkArea;
        var x = Math.Max(workArea.X, workArea.X + workArea.Width - PanelWidth - EdgeMargin);
        var y = Math.Max(workArea.Y, workArea.Y + workArea.Height - PanelHeight - EdgeMargin);
        appWindow.MoveAndResize(new RectInt32(x, y, PanelWidth, PanelHeight));
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            // Anything else taking focus closes the flyout, as the tray flyouts in Windows do.
            if (!StaysOpen && ViewModel.CanCloseOnDeactivate)
                Close();
            return;
        }

        // Keyboard shortcuts need focus inside the window.
        TrayListView.Focus(FocusState.Programmatic);
    }

    private void OnSelectAllInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        => args.Handled = ViewModel.HandleSelectAll();

    private void OnDeleteInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        => args.Handled = ViewModel.HandleDelete();

    private void OnEscapeInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        => args.Handled = ViewModel.HandleEscape();
}
