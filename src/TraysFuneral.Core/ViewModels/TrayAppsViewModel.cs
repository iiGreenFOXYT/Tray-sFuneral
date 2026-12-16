using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Presentation;
using TraysFuneral.Core.Services;

namespace TraysFuneral.Core.ViewModels;

/// <summary>
/// The hub: the quick tools, and the apps in the notification area with their pins. Clicking a row clicks the app's
/// own icon; its menu opens the app's own menu, pins it, restarts, ends or starts it. The search box filters tools and
/// apps together, and Enter runs the first match.
/// Bulk endings ask first; nothing ends unless the user confirms. Bulk actions only touch the apps the list shows,
/// so an app hidden by the search box is never ended by End all.
/// </summary>
public sealed partial class TrayAppsViewModel : ObservableObject
{
    private static readonly (QuickToolId Id, string Icon)[] ToolIcons =
    [
        (QuickToolId.ShowAllIcons, "eye"),
        (QuickToolId.KeepAwake, "coffee"),
        (QuickToolId.VolumeMixer, "volume-2"),
        (QuickToolId.Screenshot, "scissors"),
        (QuickToolId.ClipboardHistory, "clipboard"),
        (QuickToolId.TaskManager, "activity"),
        (QuickToolId.StartupApps, "gauge"),
        (QuickToolId.Memory, "memory-stick"),
    ];

    private readonly ITrayAppService _service;
    private readonly IDialogService _dialogs;
    private readonly ILocalizer _text;
    private readonly IShellService _shell;
    private readonly HubServices? _hub;
    private readonly List<TrayApp> _all = [];
    private readonly List<QuickToolItem> _tools = [];
    private string _statusText;
    private bool _loaded;

    /// <summary>Creates the view model. Without <paramref name="hub"/> there are no quick tools and no pins.</summary>
    public TrayAppsViewModel(ITrayAppService service, IDialogService dialogs, ILocalizer text, IShellService shell, HubServices? hub = null)
    {
        _service = service;
        _dialogs = dialogs;
        _text = text;
        _shell = shell;
        _hub = hub;
        _statusText = text.Get("StatusReady");

        if (hub is not null)
        {
            _tools.AddRange(ToolIcons.Select(t => new QuickToolItem(t.Id, t.Icon, text)));
            UpdateSwitches();
        }

        ApplyView();
    }

    /// <summary>Raised when a quick tool opens another page of the flyout.</summary>
    public event EventHandler<ShellPage>? PageRequested;

    /// <summary>
    /// Raised before the app clicks an app's own icon or opens a Windows tool, so the flyout gets out of the way first.
    /// </summary>
    public event EventHandler? DismissRequested;

    /// <summary>Gets the apps the list shows: the last scan and the pins, narrowed by <see cref="FilterText"/>, pinned first, then ordered by <see cref="Order"/>.</summary>
    public ObservableCollection<TrayApp> Apps { get; } = [];

    /// <summary>Gets the quick tools that match <see cref="FilterText"/>.</summary>
    public ObservableCollection<QuickToolItem> Tools { get; } = [];

    /// <summary>Gets the line under the list that says what just happened.</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>Gets whether apps can be pinned: true when the hub has its services.</summary>
    public bool CanPin => _hub is not null;

    /// <summary>Gets whether any quick tool matches the search box, so the tools row shows.</summary>
    [ObservableProperty]
    public partial bool HasTools { get; private set; }

    /// <summary>Gets whether the last scan worked and found nothing, so the page can say so instead of showing a blank list.</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    /// <summary>Gets whether the scan found apps but none matches the search box.</summary>
    [ObservableProperty]
    public partial bool NoMatches { get; private set; }

    /// <summary>Gets whether the list is being read, so the page shows a progress bar instead of a stale or empty list.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Gets whether the last scan failed, so the page can say so instead of showing a blank list.</summary>
    [ObservableProperty]
    public partial bool LoadFailed { get; private set; }

    /// <summary>Gets or sets the search box text. Matches tool names and an app's name, process name and program path.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = "";

    /// <summary>Gets or sets how the list is ordered.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OrderIndex))]
    public partial TrayAppOrder Order { get; set; }

    /// <summary>Gets or sets <see cref="Order"/> as a number, for the sort box's selected index.</summary>
    public int OrderIndex
    {
        get => (int)Order;
        set => Order = Enum.IsDefined((TrayAppOrder)value) ? (TrayAppOrder)value : TrayAppOrder.TrayOrder;
    }

    /// <summary>Clears the search box.</summary>
    /// <returns>False when it was already empty.</returns>
    public bool ClearFilter()
    {
        if (FilterText.Length == 0)
            return false;

        FilterText = "";
        return true;
    }

    /// <summary>
    /// Enter in the search box: runs the first tool that matches, or else clicks the first app that matches.
    /// Does nothing while the search box is empty.
    /// </summary>
    public Task RunFirstMatchAsync()
    {
        if (string.IsNullOrWhiteSpace(FilterText))
            return Task.CompletedTask;

        if (Tools.Count > 0)
            return RunToolCommand.ExecuteAsync(Tools[0]);

        return Apps.Count > 0 ? OpenAppCommand.ExecuteAsync(Apps[0]) : Task.CompletedTask;
    }

    partial void OnFilterTextChanged(string value) => ApplyView();

    partial void OnOrderChanged(TrayAppOrder value) => ApplyView();

    /// <summary>Scans the notification area again.</summary>
    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsLoading = true;
        try
        {
            await ReloadAsync();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ReloadAsync()
    {
        StatusText = _text.Get("StatusScanning");
        LoadFailed = false;
        _loaded = false;
        _all.Clear();
        ApplyView();

        try
        {
            _all.AddRange(await _service.ScanAsync());
            var found = _all.Count;
            AddPins();
            _loaded = true;
            UpdateSwitches();
            ApplyView();
            StatusText = _text.Format("StatusTrayFound", found);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Debug.WriteLine($"Tray scan failed: {ex.Message}");
            LoadFailed = true;
            AddPins();
            ApplyView();
            StatusText = _text.Get("StatusScanFailed");
        }
    }

    /// <summary>Selects every app shown that can be ended or started, or clears the selection when all of them are selected.</summary>
    [RelayCommand]
    private void ToggleSelectAll()
    {
        var selectable = Apps.Where(a => a.CanControl).ToList();
        var select = selectable.Any(a => !a.IsSelected);
        foreach (var app in selectable)
            app.IsSelected = select;
    }

    /// <summary>Ends the selected running apps after the user confirms.</summary>
    [RelayCommand]
    private async Task EndSelectedAsync()
    {
        var selected = Apps.Where(a => a.IsSelected && a.CanEnd).ToList();
        if (selected.Count == 0)
        {
            StatusText = _text.Get("StatusNothingSelected");
            return;
        }

        await EndManyAsync(selected, "ConfirmEndTitle");
    }

    /// <summary>Ends every running app the list shows after the user confirms.</summary>
    [RelayCommand]
    private async Task EndAllAsync()
    {
        var running = Apps.Where(a => a.CanEnd).ToList();
        if (running.Count > 0)
            await EndManyAsync(running, "ConfirmEndAllTitle");
    }

    /// <summary>Ends one app from its row. The row button is the confirmation.</summary>
    [RelayCommand]
    private async Task EndAppAsync(TrayApp? app)
    {
        if (app is null || !app.CanEnd)
            return;

        if (await _service.EndAsync(app))
        {
            app.IsRunning = false;
            StatusText = _text.Format("StatusEndedOne", app.Name);
        }
        else
        {
            StatusText = _text.Format("StatusEndOneFailed", app.Name);
        }
    }

    /// <summary>Ends one running app and starts it again, from its row's menu. Choosing the menu item is the confirmation.</summary>
    [RelayCommand]
    private async Task RestartAppAsync(TrayApp? app)
    {
        if (app is null || !app.CanEnd)
            return;

        switch (await _service.RestartAsync(app))
        {
            case RestartResult.Restarted:
                StatusText = _text.Format("StatusRestartedOne", app.Name);
                break;
            case RestartResult.NotStarted:
                app.IsRunning = false;
                StatusText = _text.Format("StatusRestartNotStarted", app.Name);
                break;
            default:
                StatusText = _text.Format("StatusEndOneFailed", app.Name);
                break;
        }
    }

    /// <summary>Starts the selected stopped apps again.</summary>
    [RelayCommand]
    private async Task StartSelectedAsync()
    {
        var selected = Apps.Where(a => a.IsSelected && a.CanStart).ToList();
        if (selected.Count == 0)
        {
            StatusText = _text.Get("StatusNothingSelected");
            return;
        }

        var started = 0;
        foreach (var app in selected)
        {
            if (await _service.StartAsync(app))
            {
                app.IsRunning = true;
                started++;
            }
        }

        StatusText = started > 0
            ? _text.Format("StatusStarted", started, selected.Count)
            : _text.Get("StatusStartFailed");
    }

    /// <summary>Starts one app again from its row.</summary>
    [RelayCommand]
    private async Task StartAppAsync(TrayApp? app)
    {
        if (app is null || !app.CanStart)
            return;

        if (await _service.StartAsync(app))
        {
            app.IsRunning = true;
            StatusText = _text.Format("StatusStartedOne", app.Name);
        }
        else
        {
            StatusText = _text.Format("StatusStartOneFailed", app.Name);
        }
    }

    /// <summary>
    /// A click on a row, or Enter on it: clicks the app's own icon, so it does what it does in the notification area
    /// (usually opens its window). A stopped or pinned app that is not there starts instead.
    /// </summary>
    [RelayCommand]
    private async Task OpenAppAsync(TrayApp? app)
    {
        if (app is null)
            return;

        if (!app.HasIcon || !app.IsRunning)
        {
            await StartAppAsync(app);
            return;
        }

        await ClickIconAsync(app, TrayClick.Primary);
    }

    /// <summary>Opens the app's own menu, the one its icon shows on a right click.</summary>
    [RelayCommand]
    private async Task OpenAppMenuAsync(TrayApp? app)
    {
        if (app is null || !app.HasIcon || !app.IsRunning)
            return;

        await ClickIconAsync(app, TrayClick.Secondary);
    }

    /// <summary>Pins the app to the top of the list, or unpins it. Pins are saved and stay when the app is not running.</summary>
    [RelayCommand]
    private void TogglePin(TrayApp? app)
    {
        if (app is null || _hub is null || string.IsNullOrEmpty(app.ExePath))
            return;

        var pin = !app.IsPinned;
        _hub.Settings.Update(s =>
        {
            s.Pinned.RemoveAll(p => WindowsPath.SameFile(p.ExePath, app.ExePath));
            if (pin)
                s.Pinned.Add(new PinnedApp(app.ExePath, app.Name));
        });

        app.IsPinned = pin;
        if (!pin && !app.HasIcon)
            _all.Remove(app);

        ApplyView();
        StatusText = _text.Format(pin ? "StatusPinned" : "StatusUnpinned", app.Name);
    }

    /// <summary>Runs a quick tool: flips a switch, opens a page, or opens a Windows tool.</summary>
    [RelayCommand]
    private async Task RunToolAsync(QuickToolItem? tool)
    {
        if (tool is null || _hub is null)
            return;

        switch (tool.Id)
        {
            case QuickToolId.ShowAllIcons:
                var show = !tool.IsOn;
                if (await _hub.ShowAllIcons.SetAsync(show))
                {
                    tool.IsOn = show;
                    StatusText = _text.Get(show ? "StatusShowAllOn" : "StatusShowAllOff");
                }
                else
                {
                    StatusText = _text.Get("StatusShowAllFailed");
                }

                break;

            case QuickToolId.KeepAwake:
                _hub.KeepAwake.Set(!tool.IsOn);
                tool.IsOn = _hub.KeepAwake.IsOn;
                StatusText = _text.Get(tool.IsOn ? "StatusKeepAwakeOn" : "StatusKeepAwakeOff");
                break;

            case QuickToolId.StartupApps:
                PageRequested?.Invoke(this, ShellPage.Startup);
                break;

            case QuickToolId.Memory:
                PageRequested?.Invoke(this, ShellPage.Memory);
                break;

            default:
                var target = tool.Id switch
                {
                    QuickToolId.VolumeMixer => SystemTool.VolumeMixer,
                    QuickToolId.Screenshot => SystemTool.Screenshot,
                    QuickToolId.ClipboardHistory => SystemTool.ClipboardHistory,
                    _ => SystemTool.TaskManager,
                };
                DismissRequested?.Invoke(this, EventArgs.Empty);
                if (!await Task.Run(() => _hub.Launcher.Launch(target)))
                    StatusText = _text.Format("StatusLaunchFailed", tool.Title);
                break;
        }
    }

    /// <summary>Opens the app's folder in File Explorer with its program selected.</summary>
    [RelayCommand]
    private async Task OpenFileLocationAsync(TrayApp? app)
    {
        if (app is null)
            return;

        var path = app.ExePath;
        var opened = WindowsPath.IsFullPath(path) && await Task.Run(() => _shell.ShowInFolder(path));
        if (!opened)
            StatusText = _text.Format("StatusOpenLocationFailed", app.Name);
    }

    private async Task ClickIconAsync(TrayApp app, TrayClick click)
    {
        DismissRequested?.Invoke(this, EventArgs.Empty);
        if (!await _service.ClickIconAsync(app, click))
            StatusText = _text.Format("StatusClickFailed", app.Name);
    }

    private async Task EndManyAsync(List<TrayApp> apps, string titleKey)
    {
        var request = ConfirmRequest.For(_text, titleKey, "ConfirmEndMessage", "ConfirmEndButton", apps.Select(a => a.Name).ToList());
        if (!await _dialogs.ConfirmAsync(request))
            return;

        var ended = 0;
        foreach (var app in apps)
        {
            if (await _service.EndAsync(app))
            {
                app.IsRunning = false;
                app.IsSelected = false;
                ended++;
            }
        }

        StatusText = ended > 0
            ? _text.Format("StatusEnded", ended, apps.Count)
            : _text.Get("StatusEndFailed");
    }

    /// <summary>Marks the pinned apps the scan found, and adds a row for each pinned app that has no icon now.</summary>
    private void AddPins()
    {
        if (_hub is null)
            return;

        foreach (var pin in _hub.Settings.Current.Pinned)
        {
            var found = _all.Where(a => WindowsPath.SameFile(a.ExePath, pin.ExePath)).ToList();
            foreach (var app in found)
                app.IsPinned = true;

            if (found.Count == 0)
            {
                _all.Add(new TrayApp
                {
                    ProcessName = WindowsPath.FileNameWithoutExtension(pin.ExePath),
                    Name = pin.Name,
                    ExePath = pin.ExePath,
                    HasIcon = false,
                    IsRunning = false,
                    IsPinned = true,
                });
            }
        }
    }

    private void UpdateSwitches()
    {
        if (_hub is null)
            return;

        foreach (var tool in _tools)
        {
            tool.IsOn = tool.Id switch
            {
                QuickToolId.ShowAllIcons => _hub.ShowAllIcons.IsOn,
                QuickToolId.KeepAwake => _hub.KeepAwake.IsOn,
                _ => false,
            };
        }
    }

    /// <summary>Rebuilds <see cref="Apps"/> and <see cref="Tools"/> from the last scan, the search box and the order.</summary>
    private void ApplyView()
    {
        var shown = _all.Where(a => ListFilter.Matches(FilterText, a.Name, a.ProcessName, a.ExePath));
        shown = Order switch
        {
            TrayAppOrder.Name => shown.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase),
            TrayAppOrder.Memory => shown.OrderByDescending(a => a.MemoryBytes ?? -1),
            _ => shown,
        };
        var ordered = shown.ToList();
        var list = ordered.Where(a => a.IsPinned).Concat(ordered.Where(a => !a.IsPinned)).ToList();

        // Nothing hidden by the search box stays selected, so a bulk action never touches an app the user cannot see.
        foreach (var hidden in _all.Except(list))
            hidden.IsSelected = false;

        Apps.Clear();
        foreach (var app in list)
            Apps.Add(app);

        Tools.Clear();
        foreach (var tool in _tools.Where(t => t.Matches(FilterText)))
            Tools.Add(tool);
        HasTools = Tools.Count > 0;

        IsEmpty = _loaded && _all.Count == 0;
        NoMatches = _all.Count > 0 && list.Count == 0;
    }
}
