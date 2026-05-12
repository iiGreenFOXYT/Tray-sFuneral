using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Models;
using TraysFuneral.Services;

namespace TraysFuneral.ViewModels;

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

    [RelayCommand]
    private void Refresh()
    {
        StatusText = "Scanning tray icons...";
        TrayApps.Clear();

        var apps = _detectionService.ScanTrayIcons();
        foreach (var app in apps)
        {
            TrayApps.Add(app);
        }

        RunningCount = TrayApps.Count(a => a.IsRunning);
        StatusText = $"Detected {TrayApps.Count} tray app(s)";
    }

    [RelayCommand]
    private void ToggleSelectAll()
    {
        SelectAll = !SelectAll;
        foreach (var app in TrayApps)
        {
            app.IsSelected = SelectAll;
        }
    }

    [RelayCommand]
    private void KillSelected()
    {
        var selected = TrayApps.Where(a => a.IsSelected && a.IsRunning).ToList();
        foreach (var app in selected)
        {
            _processService.KillProcess(app.Pid);
            app.IsRunning = false;
        }

        RunningCount = TrayApps.Count(a => a.IsRunning);
        StatusText = $"Killed {selected.Count} app(s)";
    }

    [RelayCommand]
    private void KillAll()
    {
        var running = TrayApps.Where(a => a.IsRunning).ToList();
        foreach (var app in running)
        {
            _processService.KillProcess(app.Pid);
            app.IsRunning = false;
        }

        RunningCount = 0;
        StatusText = $"Killed {running.Count} app(s)";
    }

    [RelayCommand]
    private void StartSelected()
    {
        var selected = TrayApps.Where(a => a.IsSelected && !a.IsRunning && !string.IsNullOrEmpty(a.ExePath)).ToList();
        foreach (var app in selected)
        {
            _processService.StartProcess(app.ExePath);
        }

        StatusText = $"Started {selected.Count} app(s)";
    }

    [RelayCommand]
    private void StartAll()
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
