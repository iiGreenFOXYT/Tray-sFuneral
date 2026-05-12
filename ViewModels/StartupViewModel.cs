using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Models;
using TraysFuneral.Services;

namespace TraysFuneral.ViewModels;

public partial class StartupViewModel : ObservableObject
{
    private readonly StartupService _startupService;

    public StartupViewModel()
    {
        _startupService = new StartupService();
    }

    public ObservableCollection<StartupEntry> StartupEntries { get; } = new();

    [ObservableProperty]
    private string _statusText = "Ready";

    public event Action? NavigateBackRequested;

    [RelayCommand]
    private void Refresh()
    {
        StatusText = "Loading startup entries...";
        StartupEntries.Clear();

        var entries = _startupService.GetStartupEntries();
        foreach (var entry in entries)
        {
            StartupEntries.Add(entry);
        }

        StatusText = $"{StartupEntries.Count} startup app(s)";
    }

    [RelayCommand]
    private void DisableSelected()
    {
        var selected = StartupEntries.Where(e => e.IsSelected && e.IsEnabled).ToList();
        foreach (var entry in selected)
        {
            _startupService.SetEnabled(entry, false);
            entry.IsEnabled = false;
        }

        StatusText = $"Disabled {selected.Count} app(s) from startup";
    }

    [RelayCommand]
    private void EnableSelected()
    {
        var selected = StartupEntries.Where(e => e.IsSelected && !e.IsEnabled).ToList();
        foreach (var entry in selected)
        {
            _startupService.SetEnabled(entry, true);
            entry.IsEnabled = true;
        }

        StatusText = $"Enabled {selected.Count} app(s) at startup";
    }

    [RelayCommand]
    private void GoBack()
    {
        NavigateBackRequested?.Invoke();
    }
}
