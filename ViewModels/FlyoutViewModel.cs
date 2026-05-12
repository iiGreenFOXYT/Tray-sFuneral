using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Models;
using TraysFuneral.Services;

namespace TraysFuneral.ViewModels;

/// <summary>
/// ViewModel for managing tray application detection and process control.
/// </summary>
public partial class FlyoutViewModel : ObservableObject
{
    private readonly TrayDetectionService _detectionService;
    private readonly ProcessControlService _processService;

    public FlyoutViewModel()
    {
        _detectionService = new TrayDetectionService();
        _processService = new ProcessControlService();
    }

    public ObservableCollection<TrayApp> TrayApps { get; } = new();

    [ObservableProperty]
    private bool _selectAll;

    [ObservableProperty]
    private int _runningCount;

    [ObservableProperty]
    private bool _showStartupPage;

    [ObservableProperty]
    private string _statusText = "Ready";

    [ObservableProperty]
    private bool _isLoading;

    /// <summary>
    /// Scans for tray applications and updates the view.
    /// </summary>
    [RelayCommand]
    private void Refresh()
    {
        StatusText = "Scanning tray icons...";
        IsLoading = true;
        TrayApps.Clear();

        try
        {
            var apps = _detectionService.ScanTrayIcons();
            foreach (var app in apps)
            {
                TrayApps.Add(app);
            }

            RunningCount = TrayApps.Count(a => a.IsRunning);
            StatusText = $"Detected {TrayApps.Count} tray app(s)";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error refreshing tray icons: {ex.Message}");
            StatusText = "Error scanning tray icons";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Toggles selection of all tray applications.
    /// </summary>
    [RelayCommand]
    private void ToggleSelectAll()
    {
        SelectAll = !SelectAll;
        foreach (var app in TrayApps)
        {
            app.IsSelected = SelectAll;
        }
    }

    /// <summary>
    /// Kills all selected running applications.
    /// </summary>
    [RelayCommand]
    private void KillSelected()
    {
        var selected = TrayApps.Where(a => a.IsSelected && a.IsRunning).ToList();
        int successCount = 0;

        foreach (var app in selected)
        {
            if (_processService.TryKillProcess(app.Pid))
            {
                app.IsRunning = false;
                successCount++;
            }
        }

        RunningCount = TrayApps.Count(a => a.IsRunning);
        StatusText = successCount > 0 
            ? $"Killed {successCount}/{selected.Count} app(s)" 
            : "Failed to kill selected apps";
    }

    /// <summary>
    /// Kills all running tray applications.
    /// </summary>
    [RelayCommand]
    private void KillAll()
    {
        var running = TrayApps.Where(a => a.IsRunning).ToList();
        int successCount = 0;

        foreach (var app in running)
        {
            if (_processService.TryKillProcess(app.Pid))
            {
                app.IsRunning = false;
                successCount++;
            }
        }

        RunningCount = 0;
        StatusText = successCount > 0 
            ? $"Killed {successCount}/{running.Count} app(s)" 
            : "Failed to kill any running apps";
    }

    /// <summary>
    /// Starts all selected stopped applications.
    /// </summary>
    [RelayCommand]
    private void StartSelected()
    {
        var selected = TrayApps.Where(a => a.IsSelected && !a.IsRunning && !string.IsNullOrEmpty(a.ExePath)).ToList();
        int successCount = 0;

        foreach (var app in selected)
        {
            if (_processService.TryStartProcess(app.ExePath))
            {
                app.IsRunning = true;
                successCount++;
            }
        }

        RunningCount = TrayApps.Count(a => a.IsRunning);
        StatusText = successCount > 0 
            ? $"Started {successCount}/{selected.Count} app(s)" 
            : "Failed to start any applications";
    }

    /// <summary>
    /// Restarts the selected applications.
    /// </summary>
    [RelayCommand]
    private async Task RestartSelectedAsync()
    {
        var selected = TrayApps.Where(a => a.IsSelected && a.IsRunning && !string.IsNullOrEmpty(a.ExePath)).ToList();
        int successCount = 0;

        foreach (var app in selected)
        {
            if (await _processService.TryRestartProcessAsync(app.Pid, app.ExePath))
            {
                successCount++;
            }
        }

        Refresh();
        StatusText = successCount > 0 
            ? $"Restarted {successCount}/{selected.Count} app(s)" 
            : "Failed to restart applications";
    }

    /// <summary>
    /// Navigates to the startup manager page.
    /// </summary>
    [RelayCommand]
    private void ShowStartupManager()
    {
        ShowStartupPage = true;
    }
} StartAll()
    {
        var stopped = TrayApps.Where(a => !a.IsRunning && !string.IsNullOrEmpty(a.ExePath)).ToList();
        foreach (var app in stopped)
        {
            _processService.StartProcess(app.ExePath);
        }

        StatusText = $"Started {stopped.Count} app(s)";
    }

    [RelayCommand]
    private void RestartSelected()
    {
        var selected = TrayApps.Where(a => a.IsSelected && a.IsRunning).ToList();
        foreach (var app in selected)
        {
            _processService.RestartProcess(app.Pid, app.ExePath);
        }

        StatusText = $"Restarted {selected.Count} app(s)";
    }

    [RelayCommand]
    private void ToggleApp(TrayApp? app)
    {
        if (app is null) return;
        app.IsSelected = !app.IsSelected;
    }

    [RelayCommand]
    private void KillApp(TrayApp? app)
    {
        if (app is null || !app.IsRunning) return;
        _processService.KillProcess(app.Pid);
        app.IsRunning = false;
        RunningCount = TrayApps.Count(a => a.IsRunning);
    }

    [RelayCommand]
    private void StartApp(TrayApp? app)
    {
        if (app is null || app.IsRunning || string.IsNullOrEmpty(app.ExePath)) return;
        _processService.StartProcess(app.ExePath);
    }

    [RelayCommand]
    private void OpenStartup()
    {
        ShowStartupPage = true;
    }

    public void CloseStartup()
    {
        ShowStartupPage = false;
    }
}
