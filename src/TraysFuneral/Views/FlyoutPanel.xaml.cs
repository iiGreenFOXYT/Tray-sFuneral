using System.ComponentModel;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows.Input;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.ViewModels;
using TraysFuneral.Platform;
using Windows.Graphics;
using Windows.System;
using Windows.UI.ViewManagement;
using WinRT.Interop;

namespace TraysFuneral.Views;

/// <summary>
/// The flyout above the notification area. Only wiring lives here; behaviour is in <see cref="ShellViewModel"/>.
/// </summary>
public sealed partial class FlyoutPanel : Window
{
    /// <summary>Size in effective pixels (at 100% scaling); multiplied by the display's scale.</summary>
    private const int PanelWidth = 400;
    private const int PanelHeight = 640;
    private const int EdgeMargin = 12;

    /// <summary>How long a page takes to appear: the length Windows uses for a fade in its own flyouts.</summary>
    private static readonly TimeSpan PageMotion = TimeSpan.FromMilliseconds(167);

    private bool _focusedOnce;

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
        viewModel.Tray.PropertyChanged += (_, e) => AnnounceStatus(e, TrayStatusText);
        viewModel.Startup.PropertyChanged += (_, e) => AnnounceStatus(e, StartupStatusText);
        if (viewModel.Memory is { } memory)
            memory.PropertyChanged += (_, e) => AnnounceStatus(e, MemoryStatusText);
        if (viewModel.Settings is { } settings)
            settings.PropertyChanged += (_, e) => AnnounceStatus(e, HotkeyStatusText, nameof(SettingsViewModel.HotkeyStatus));
        if (viewModel.Settings?.Updates is { } updates)
            updates.PropertyChanged += (_, e) => AnnounceStatus(e, UpdateStatusText, nameof(UpdatesViewModel.StatusText));
        viewModel.PropertyChanged += OnShellPropertyChanged;
        RootGrid.Loaded += async (_, _) =>
        {
            if (!StaysOpen)
                AddPageMotion();
            await viewModel.InitializeAsync();
        };
        Activated += OnActivated;

        // The update service lives as long as the app; this flyout's view of it goes with the window.
        Closed += (_, _) => viewModel.Settings?.Updates?.Dispose();

        ConfigureWindow();
    }

    /// <summary>Gets the view model the XAML binds to.</summary>
    public ShellViewModel ViewModel { get; }

    /// <summary>Gets or sets whether the window stays open when it loses focus. Only screenshots set it.</summary>
    internal bool StaysOpen { get; init; }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint hWnd);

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

        // AppWindow works in physical pixels, so the size follows the display's scale.
        var dpi = GetDpiForWindow(hWnd);
        var scale = dpi == 0 ? 1.0 : dpi / 96.0;
        var workArea = DisplayArea.Primary.WorkArea;
        var margin = (int)(EdgeMargin * scale);
        var width = Math.Min((int)(PanelWidth * scale), workArea.Width - (2 * margin));
        var height = Math.Min((int)(PanelHeight * scale), workArea.Height - (2 * margin));

        // Bottom corner of the primary display's work area, beside the notification area.
        var x = Math.Max(workArea.X, workArea.X + workArea.Width - width - margin);
        var y = Math.Max(workArea.Y, workArea.Y + workArea.Height - height - margin);
        appWindow.MoveAndResize(new RectInt32(x, y, width, height));

        DrawLikeAFlyout(hWnd);
        RootGrid.Loaded += (_, _) => MatchFrameTheme(hWnd);
        RootGrid.ActualThemeChanged += (_, _) => MatchFrameTheme(hWnd);
    }

    private const int GwlStyle = -16;
    private const nint WsDlgFrame = 0x00400000;
    private const uint SwpFlags = 0x0020 | 0x0002 | 0x0001 | 0x0004 | 0x0010; // FRAMECHANGED, NOMOVE, NOSIZE, NOZORDER, NOACTIVATE
    private const uint DwmwaUseImmersiveDarkMode = 20;
    private const uint DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;

    /// <summary>
    /// A window with no title bar keeps a thin white frame (WS_DLGFRAME, microsoft-ui-xaml #9621 and #11172). Without it,
    /// and with rounded corners asked of DWM, the panel looks like the flyouts Windows opens from the notification area.
    /// Failures leave the window as it was.
    /// </summary>
    private static void DrawLikeAFlyout(nint hWnd)
    {
        var style = NativeMethods.GetWindowLongPtr(hWnd, GwlStyle);
        if (style != 0 && (style & WsDlgFrame) != 0)
        {
            NativeMethods.SetWindowLongPtr(hWnd, GwlStyle, style & ~WsDlgFrame);
            NativeMethods.SetWindowPos(hWnd, 0, 0, 0, 0, 0, SwpFlags);
        }

        var corner = DwmwcpRound;
        _ = NativeMethods.DwmSetWindowAttribute(hWnd, DwmwaWindowCornerPreference, ref corner, sizeof(int));
    }

    /// <summary>The frame DWM draws round the panel follows the panel's own theme, so a dark panel has no light edge.</summary>
    private void MatchFrameTheme(nint hWnd)
    {
        var dark = RootGrid.ActualTheme == ElementTheme.Dark ? 1 : 0;
        _ = NativeMethods.DwmSetWindowAttribute(hWnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            // A window can report Deactivated before it was ever active (the click that opened it still belongs to the
            // taskbar); closing then would make the flyout vanish as it opens.
            if (!_focusedOnce)
                return;

            // Anything else taking focus closes the flyout, as the tray flyouts in Windows do.
            if (!StaysOpen && ViewModel.CanCloseOnDeactivate)
                Close();
            return;
        }

        // Type to search: the search box has focus when the hub opens.
        if (!_focusedOnce)
        {
            _focusedOnce = true;
            TrayFilterBox.Focus(FocusState.Programmatic);
        }
    }

    /// <summary>Brings the Updates section into view. Only screenshots use it.</summary>
    internal void ShowUpdatesSection()
        => UpdatesHeader.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = false, VerticalAlignmentRatio = 0 });

    /// <summary>
    /// A page that appears fades in and rises a few pixels, as Windows flyouts do, so the eye follows the change. Only
    /// when "Animation effects" is on in Settings, Accessibility, Visual effects; otherwise pages switch at once.
    /// </summary>
    private void AddPageMotion()
    {
        if (!new UISettings().AnimationsEnabled)
            return;

        var compositor = ElementCompositionPreview.GetElementVisual(RootGrid).Compositor;
        var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1f));
        foreach (UIElement page in new FrameworkElement[] { HubPage, StartupPage, MemoryPage, SettingsPage })
        {
            var fade = compositor.CreateScalarKeyFrameAnimation();
            fade.Target = "Opacity";
            fade.InsertKeyFrame(0f, 0f);
            fade.InsertKeyFrame(1f, 1f, easing);
            fade.Duration = PageMotion;

            var rise = compositor.CreateVector3KeyFrameAnimation();
            rise.Target = "Translation";
            rise.InsertKeyFrame(0f, new Vector3(0f, 8f, 0f));
            rise.InsertKeyFrame(1f, Vector3.Zero, easing);
            rise.Duration = PageMotion;

            var show = compositor.CreateAnimationGroup();
            show.Add(fade);
            show.Add(rise);
            ElementCompositionPreview.SetIsTranslationEnabled(page, true);
            ElementCompositionPreview.SetImplicitShowAnimation(page, show);
        }
    }

    /// <summary>
    /// After a page change the keyboard focus goes to the new page (its search box or first control), so it is never
    /// left on a button that just disappeared and Tab starts where the user is looking.
    /// </summary>
    private void OnShellPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ShellViewModel.CurrentPage))
            return;

        DispatcherQueue.TryEnqueue(() =>
        {
            var target = ViewModel.CurrentPage switch
            {
                ShellPage.Tray => TrayFilterBox,
                ShellPage.Startup => StartupFilterBox,
                ShellPage.Memory => MemoryListView,
                _ => FocusManager.FindFirstFocusableElement(SettingsPage) as Control,
            };
            target?.Focus(FocusState.Programmatic);
        });
    }

    /// <summary>Whether the user is typing in a box, where Ctrl+A and Delete edit the text.</summary>
    private bool IsTyping()
        => RootGrid.XamlRoot is { } root && FocusManager.GetFocusedElement(root) is TextBox;

    private void OnSelectAllInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        => args.Handled = !IsTyping() && ViewModel.HandleSelectAll();

    private void OnDeleteInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        => args.Handled = !IsTyping() && ViewModel.HandleDelete();

    private void OnEscapeInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        => args.Handled = ViewModel.HandleEscape();

    private void OnRefreshInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        => args.Handled = ViewModel.HandleRefresh();

    private void OnFindInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (ViewModel.ShowSettingsPage || ViewModel.ShowMemoryPage)
            ViewModel.GoBackCommand.Execute(null);

        var box = ViewModel.ShowStartupPage ? StartupFilterBox : TrayFilterBox;
        box.Focus(FocusState.Keyboard);
        box.SelectAll();
        args.Handled = true;
    }

    /// <summary>Enter runs the first match; Down moves into the tools, or the list when no tool matches.</summary>
    private async void OnTraySearchKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            e.Handled = true;
            await ViewModel.Tray.RunFirstMatchAsync();
        }
        else if (e.Key == VirtualKey.Down)
        {
            e.Handled = true;
            Control target = ViewModel.Tray.HasTools ? ToolsGrid : TrayListView;
            target.Focus(FocusState.Keyboard);
        }
    }

    private async void OnToolClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is QuickToolItem tool)
            await ViewModel.Tray.RunToolCommand.ExecuteAsync(tool);
    }

    /// <summary>A click on a row, or Enter on it, clicks the app's own icon.</summary>
    private async void OnAppClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is TrayApp app)
            await ViewModel.Tray.OpenAppCommand.ExecuteAsync(app);
    }

    /// <summary>The row menu, from a right click, Shift+F10 or the Menu key, offering only what applies to the row.</summary>
    private void OnTrayListContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        if (args.OriginalSource is not FrameworkElement { DataContext: TrayApp app } target
            || RootGrid.Resources["TrayRowMenu"] is not MenuFlyout menu)
            return;

        var tray = ViewModel.Tray;
        foreach (var item in menu.Items.OfType<MenuFlyoutItem>())
        {
            var (command, visible) = Entry(item.Tag as string);
            item.Command = command;
            item.CommandParameter = app;
            item.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }

        (ICommand Command, bool Visible) Entry(string? tag) => tag switch
        {
            "AppMenu" => (tray.OpenAppMenuCommand, app.HasIcon && app.IsRunning),
            "Pin" => (tray.TogglePinCommand, tray.CanPin && app.CanControl && !app.IsPinned),
            "Unpin" => (tray.TogglePinCommand, app.IsPinned),
            "Restart" => (tray.RestartAppCommand, app.CanEnd),
            "End" => (tray.EndAppCommand, app.CanEnd),
            "Start" => (tray.StartAppCommand, app.CanStart),
            _ => (tray.OpenFileLocationCommand, app.CanControl),
        };

        ShowMenu(menu, target, args);
    }

    private void OnStartupListContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        if (args.OriginalSource is FrameworkElement { DataContext: StartupEntry entry } target)
            ShowLocationMenu(ViewModel.Startup.OpenFileLocationCommand, entry, target, args);
    }

    private void OnMemoryListContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        if (args.OriginalSource is FrameworkElement { DataContext: MemoryGroup group } target && ViewModel.Memory is { } memory)
            ShowLocationMenu(memory.OpenFileLocationCommand, group, target, args);
    }

    private void ShowLocationMenu(ICommand command, object item, FrameworkElement target, ContextRequestedEventArgs args)
    {
        if (RootGrid.Resources["FileLocationMenu"] is not MenuFlyout menu)
            return;

        foreach (var entry in menu.Items.OfType<MenuFlyoutItem>())
        {
            entry.Command = command;
            entry.CommandParameter = item;
        }

        ShowMenu(menu, target, args);
    }

    private static void ShowMenu(MenuFlyout menu, FrameworkElement target, ContextRequestedEventArgs args)
    {
        if (args.TryGetPosition(target, out var point))
            menu.ShowAt(target, new FlyoutShowOptions { Position = point });
        else
            menu.ShowAt(target);
        args.Handled = true;
    }

    /// <summary>
    /// Tells Narrator that a status line changed, so it reads the new text. Queued, so the bound text has
    /// updated before Narrator reads it.
    /// </summary>
    private void AnnounceStatus(PropertyChangedEventArgs e, TextBlock line, string property = nameof(TrayAppsViewModel.StatusText))
    {
        if (e.PropertyName != property)
            return;

        DispatcherQueue.TryEnqueue(() =>
        {
            if (line.Visibility == Visibility.Visible)
            {
                (FrameworkElementAutomationPeer.FromElement(line) ?? FrameworkElementAutomationPeer.CreatePeerForElement(line))
                    ?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            }
        });
    }
}
