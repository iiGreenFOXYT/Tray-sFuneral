using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Models;
using TraysFuneral.Services;

namespace TraysFuneral.ViewModels;

/// <summary>
/// ViewModel for managing Windows startup applications.
/// </summary>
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

    [ObservableProperty]
    private bool _isLoading;

    public event Action? NavigateBackRequested;

    /// <summary>
    /// Loads all startup entries and displays them.
    /// </summary>
    [RelayCommand]
    private void Refresh()
    {
        StatusText = "Loading startup entries...";
        IsLoading = true;
        StartupEntries.Clear();

        try
        {
            var entries = _startupService.GetStartupEntries();
            foreach (var entry in entries)
            {
                StartupEntries.Add(entry);
            }

            StatusText = $"{StartupEntries.Count} startup app(s)";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading startup entries: {ex.Message}");
            StatusText = "Error loading startup applications";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Disables all selected startup entries.
    /// </summary>
    [RelayCommand]
    private void DisableSelected()
    {
        var selected = StartupEntries.Where(e => e.IsSelected && e.IsEnabled).ToList();
        int successCount = 0;

        foreach (var entry in selected)
        {
            if (_startupService.TrySetEnabled(entry, false))
            {
                entry.IsEnabled = false;
                successCount++;
            }
        }

        StatusText = successCount > 0
            ? $"Disabled {successCount}/{selected.Count} app(s) from startup"
            : "Failed to disable selected apps";
    }

    /// <summary>
    /// Enables all selected startup entries.
    /// </summary>
    [RelayCommand]
    private void EnableSelected()
    {
        var selected = StartupEntries.Where(e => e.IsSelected && !e.IsEnabled).ToList();
        int successCount = 0;

        foreach (var entry in selected)
        {
            if (_startupService.TrySetEnabled(entry, true))
            {
                entry.IsEnabled = true;
                successCount++;
            }
        }

        StatusText = successCount > 0
            ? $"Enabled {successCount}/{selected.Count} app(s) at startup"
            : "Failed to enable selected apps";
    }

    /// <summary>
    /// Disables all startup entries at once.
    /// </summary>
    [RelayCommand]
    private void DisableAll()
    {
        var enabled = StartupEntries.Where(e => e.IsEnabled).ToList();
        int successCount = 0;

        foreach (var entry in enabled)
        {
            if (_startupService.TrySetEnabled(entry, false))
            {
                entry.IsEnabled = false;
                successCount++;
            }
        }

        StatusText = successCount > 0
            ? $"Disabled {successCount}/{enabled.Count} startup app(s)"
            : "No startup apps to disable";
    }

    /// <summary>
    /// Enables all startup entries at once.
    /// </summary>
    [RelayCommand]
    private void EnableAll()
    {
        var disabled = StartupEntries.Where(e => !e.IsEnabled).ToList();
        int successCount = 0;

        foreach (var entry in disabled)
        {
            if (_startupService.TrySetEnabled(entry, true))
            {
                entry.IsEnabled = true;
                successCount++;
            }
        }

        StatusText = successCount > 0
            ? $"Enabled {successCount}/{disabled.Count} startup app(s)"
            : "All apps already enabled";
    }

    /// <summary>
    /// Navigates back to the tray manager.
    /// </summary>
    [RelayCommand]
    private void GoBack()
    {
        NavigateBackRequested?.Invoke();
    }
}
