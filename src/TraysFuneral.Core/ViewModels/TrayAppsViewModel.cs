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
/// The tray page: lists the apps in the notification area, ends them, starts them again and restarts them.
/// Bulk endings ask first; nothing ends unless the user confirms. Bulk actions only touch the apps the list shows,
/// so an app hidden by the search box is never ended by End all.
/// </summary>
public sealed partial class TrayAppsViewModel : ObservableObject
{
    private readonly ITrayAppService _service;
    private readonly IDialogService _dialogs;
    private readonly ILocalizer _text;
    private readonly IShellService _shell;
    private readonly List<TrayApp> _all = [];
    private string _statusText;
    private bool _loaded;

    /// <summary>Creates the view model.</summary>
    public TrayAppsViewModel(ITrayAppService service, IDialogService dialogs, ILocalizer text, IShellService shell)
    {
        _service = service;
        _dialogs = dialogs;
        _text = text;
        _shell = shell;
        _statusText = text.Get("StatusReady");
    }

    /// <summary>Gets the apps the list shows: the last scan, narrowed by <see cref="FilterText"/> and ordered by <see cref="Order"/>.</summary>
    public ObservableCollection<TrayApp> Apps { get; } = [];

    /// <summary>Gets the line under the list that says what just happened.</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>Gets whether the last scan worked and found nothing, so the page can say so instead of showing a blank list.</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    /// <summary>Gets whether the scan found apps but none matches the search box.</summary>
    [ObservableProperty]
    public partial bool NoMatches { get; private set; }

    /// <summary>Gets whether the last scan failed, so the page can say so instead of showing a blank list.</summary>
    [ObservableProperty]
    public partial bool LoadFailed { get; private set; }

    /// <summary>Gets or sets the search box text. Matches the name, the process name and the program path.</summary>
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

    partial void OnFilterTextChanged(string value) => ApplyView();

    partial void OnOrderChanged(TrayAppOrder value) => ApplyView();

    /// <summary>Scans the notification area again.</summary>
    [RelayCommand]
    private async Task RefreshAsync()
    {
        StatusText = _text.Get("StatusScanning");
        LoadFailed = false;
        _loaded = false;
        _all.Clear();
        ApplyView();

        try
        {
            _all.AddRange(await _service.ScanAsync());
            _loaded = true;
            ApplyView();
            StatusText = _text.Format("StatusTrayFound", _all.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Debug.WriteLine($"Tray scan failed: {ex.Message}");
            LoadFailed = true;
            ApplyView();
            StatusText = _text.Get("StatusScanFailed");
        }
    }

    /// <summary>Selects every app shown, or clears the selection when every app shown is already selected.</summary>
    [RelayCommand]
    private void ToggleSelectAll()
    {
        var select = Apps.Any(a => !a.IsSelected);
        foreach (var app in Apps)
            app.IsSelected = select;
    }

    /// <summary>Ends the selected running apps after the user confirms.</summary>
    [RelayCommand]
    private async Task EndSelectedAsync()
    {
        var selected = Apps.Where(a => a.IsSelected && a.IsRunning).ToList();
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
        var running = Apps.Where(a => a.IsRunning).ToList();
        if (running.Count > 0)
            await EndManyAsync(running, "ConfirmEndAllTitle");
    }

    /// <summary>Ends one app from its row. The row button is the confirmation.</summary>
    [RelayCommand]
    private async Task EndAppAsync(TrayApp? app)
    {
        if (app is null || !app.IsRunning)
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
        if (app is null || !app.IsRunning)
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
        var selected = Apps.Where(a => a.IsSelected && !a.IsRunning && !string.IsNullOrEmpty(a.ExePath)).ToList();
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
        if (app is null || app.IsRunning)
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

    /// <summary>Rebuilds <see cref="Apps"/> from the last scan, the search box and the order.</summary>
    private void ApplyView()
    {
        var shown = _all.Where(a => ListFilter.Matches(FilterText, a.Name, a.ProcessName, a.ExePath));
        shown = Order switch
        {
            TrayAppOrder.Name => shown.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase),
            TrayAppOrder.Memory => shown.OrderByDescending(a => a.MemoryBytes ?? -1),
            _ => shown,
        };
        var list = shown.ToList();

        // Nothing hidden by the search box stays selected, so a bulk action never touches an app the user cannot see.
        foreach (var hidden in _all.Except(list))
            hidden.IsSelected = false;

        Apps.Clear();
        foreach (var app in list)
            Apps.Add(app);

        IsEmpty = _loaded && _all.Count == 0;
        NoMatches = _all.Count > 0 && list.Count == 0;
    }
}
