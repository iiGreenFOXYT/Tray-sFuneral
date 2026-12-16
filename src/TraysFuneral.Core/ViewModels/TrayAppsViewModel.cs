using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;

namespace TraysFuneral.Core.ViewModels;

/// <summary>
/// The tray page: lists the apps in the notification area, ends them and starts them again.
/// Bulk endings ask first; nothing ends unless the user confirms.
/// </summary>
public sealed partial class TrayAppsViewModel : ObservableObject
{
    private readonly ITrayAppService _service;
    private readonly IDialogService _dialogs;
    private readonly ILocalizer _text;
    private string _statusText;

    /// <summary>Creates the view model.</summary>
    public TrayAppsViewModel(ITrayAppService service, IDialogService dialogs, ILocalizer text)
    {
        _service = service;
        _dialogs = dialogs;
        _text = text;
        _statusText = text.Get("StatusReady");
    }

    /// <summary>Gets the apps found by the last scan.</summary>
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

    /// <summary>Scans the notification area again.</summary>
    [RelayCommand]
    private async Task RefreshAsync()
    {
        StatusText = _text.Get("StatusScanning");
        IsEmpty = false;
        Apps.Clear();

        try
        {
            foreach (var app in await _service.ScanAsync())
                Apps.Add(app);

            IsEmpty = Apps.Count == 0;
            StatusText = _text.Format("StatusTrayFound", Apps.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Debug.WriteLine($"Tray scan failed: {ex.Message}");
            StatusText = _text.Get("StatusScanFailed");
        }
    }

    /// <summary>Selects every app, or clears the selection when every app is already selected.</summary>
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

    /// <summary>Ends every running app in the list after the user confirms.</summary>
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
}
