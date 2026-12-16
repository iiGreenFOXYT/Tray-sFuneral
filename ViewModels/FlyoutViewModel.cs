using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Helpers;
using TraysFuneral.Models;
using TraysFuneral.Services;

namespace TraysFuneral.ViewModels;

/// <summary>
/// ViewModel for the tray app list: finds tray apps, ends them and starts them again.
/// </summary>
public partial class FlyoutViewModel : ObservableObject
{
    private readonly TrayDetectionService _detectionService = new();
    private readonly ProcessControlService _processService = new();

    public ObservableCollection<TrayApp> TrayApps { get; } = new();

    /// <summary>
    /// Set by the view. Asked before every bulk action; nothing happens unless it returns true.
    /// </summary>
    public Func<ConfirmRequest, Task<bool>>? Confirm { get; set; }

    [ObservableProperty]
    private bool _showStartupPage;

    [ObservableProperty]
    private string _statusText = Strings.Get("StatusReady");

    /// <summary>
    /// Scans for tray applications and updates the view.
    /// </summary>
    [RelayCommand]
    private void Refresh()
    {
        StatusText = Strings.Get("StatusScanning");
        TrayApps.Clear();

        try
        {
            foreach (var app in _detectionService.ScanTrayIcons())
                TrayApps.Add(app);

            StatusText = Strings.Format("StatusTrayFound", TrayApps.Count);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error refreshing tray icons: {ex.Message}");
            StatusText = Strings.Get("StatusScanFailed");
        }
    }

    /// <summary>
    /// Selects every app, or clears the selection when every app is already selected.
    /// </summary>
    [RelayCommand]
    private void ToggleSelectAll()
    {
        var select = TrayApps.Any(a => !a.IsSelected);
        foreach (var app in TrayApps)
            app.IsSelected = select;
    }

    /// <summary>
    /// Ends the selected running apps after the user confirms.
    /// </summary>
    [RelayCommand]
    private async Task KillSelectedAsync()
    {
        var selected = TrayApps.Where(a => a.IsSelected && a.IsRunning).ToList();
        if (selected.Count == 0)
        {
            StatusText = Strings.Get("StatusNothingSelected");
            return;
        }

        await KillManyAsync(selected, "ConfirmEndTitle");
    }

    /// <summary>
    /// Ends every running app in the list after the user confirms.
    /// </summary>
    [RelayCommand]
    private async Task KillAllAsync()
    {
        var running = TrayApps.Where(a => a.IsRunning).ToList();
        if (running.Count > 0)
            await KillManyAsync(running, "ConfirmEndAllTitle");
    }

    /// <summary>
    /// Ends one app from its row.
    /// </summary>
    [RelayCommand]
    private async Task KillAppAsync(TrayApp? app)
    {
        if (app is null || !app.IsRunning) return;

        if (await _processService.TryKillAsync(app))
        {
            app.IsRunning = false;
            StatusText = Strings.Format("StatusEndedOne", app.Name);
        }
        else
        {
            StatusText = Strings.Format("StatusEndOneFailed", app.Name);
        }
    }

    /// <summary>
    /// Starts the selected stopped apps again.
    /// </summary>
    [RelayCommand]
    private void StartSelected()
    {
        var selected = TrayApps.Where(a => a.IsSelected && !a.IsRunning && !string.IsNullOrEmpty(a.ExePath)).ToList();
        if (selected.Count == 0)
        {
            StatusText = Strings.Get("StatusNothingSelected");
            return;
        }

        var started = 0;
        foreach (var app in selected)
        {
            if (_processService.TryStart(app))
            {
                app.IsRunning = true;
                started++;
            }
        }

        StatusText = started > 0
            ? Strings.Format("StatusStarted", started, selected.Count)
            : Strings.Get("StatusStartFailed");
    }

    /// <summary>
    /// Starts one app again from its row.
    /// </summary>
    [RelayCommand]
    private void StartApp(TrayApp? app)
    {
        if (app is null || app.IsRunning) return;

        if (_processService.TryStart(app))
        {
            app.IsRunning = true;
            StatusText = Strings.Format("StatusStartedOne", app.Name);
        }
        else
        {
            StatusText = Strings.Format("StatusStartOneFailed", app.Name);
        }
    }

    [RelayCommand]
    private void OpenStartup() => ShowStartupPage = true;

    [RelayCommand]
    private void CloseStartup() => ShowStartupPage = false;

    private async Task KillManyAsync(List<TrayApp> apps, string titleKey)
    {
        var request = ConfirmRequest.For(titleKey, "ConfirmEndMessage", "ConfirmEndButton", apps.Select(a => a.Name).ToList());
        if (Confirm is null || !await Confirm(request))
            return;

        var ended = 0;
        foreach (var app in apps)
        {
            if (await _processService.TryKillAsync(app))
            {
                app.IsRunning = false;
                app.IsSelected = false;
                ended++;
            }
        }

        StatusText = ended > 0
            ? Strings.Format("StatusEnded", ended, apps.Count)
            : Strings.Get("StatusEndFailed");
    }
}
