using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Helpers;
using TraysFuneral.Models;
using TraysFuneral.Services;

namespace TraysFuneral.ViewModels;

/// <summary>
/// ViewModel for the startup page: lists startup entries and enables or disables this user's ones.
/// </summary>
public partial class StartupViewModel : ObservableObject
{
    private readonly StartupService _startupService = new();

    public ObservableCollection<StartupEntry> StartupEntries { get; } = new();

    /// <summary>
    /// Set by the view. Asked before disabling; nothing happens unless it returns true.
    /// </summary>
    public Func<ConfirmRequest, Task<bool>>? Confirm { get; set; }

    [ObservableProperty]
    private string _statusText = Strings.Get("StatusReady");

    /// <summary>
    /// Loads all startup entries and displays them.
    /// </summary>
    [RelayCommand]
    private void Refresh()
    {
        StatusText = Strings.Get("StatusLoadingStartup");
        StartupEntries.Clear();

        try
        {
            foreach (var entry in _startupService.GetStartupEntries())
                StartupEntries.Add(entry);

            StatusText = Strings.Format("StatusStartupFound", StartupEntries.Count);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading startup entries: {ex.Message}");
            StatusText = Strings.Get("StatusStartupFailed");
        }
    }

    /// <summary>
    /// Selects every entry this app may change, or clears the selection when all are selected.
    /// </summary>
    [RelayCommand]
    private void ToggleSelectAll()
    {
        var changeable = StartupEntries.Where(e => e.CanChange).ToList();
        var select = changeable.Any(e => !e.IsSelected);
        foreach (var entry in changeable)
            entry.IsSelected = select;
    }

    /// <summary>
    /// Disables the selected entries after the user confirms.
    /// </summary>
    [RelayCommand]
    private async Task DisableSelectedAsync()
    {
        var selected = StartupEntries.Where(e => e.IsSelected && e.IsEnabled && e.CanChange).ToList();
        if (selected.Count == 0)
        {
            StatusText = Strings.Get("StatusNothingSelected");
            return;
        }

        var request = ConfirmRequest.For("ConfirmDisableTitle", "ConfirmDisableMessage", "ConfirmDisableButton",
            selected.Select(e => e.Name).ToList());
        if (Confirm is null || !await Confirm(request))
            return;

        var done = selected.Count(e => _startupService.TrySetEnabled(e, false));
        Refresh();
        StatusText = done > 0
            ? Strings.Format("StatusDisabledCount", done, selected.Count)
            : Strings.Get("StatusDisableFailed");
    }

    /// <summary>
    /// Enables the selected entries.
    /// </summary>
    [RelayCommand]
    private void EnableSelected()
    {
        var selected = StartupEntries.Where(e => e.IsSelected && !e.IsEnabled && e.CanChange).ToList();
        if (selected.Count == 0)
        {
            StatusText = Strings.Get("StatusNothingSelected");
            return;
        }

        var done = selected.Count(e => _startupService.TrySetEnabled(e, true));
        Refresh();
        StatusText = done > 0
            ? Strings.Format("StatusEnabledCount", done, selected.Count)
            : Strings.Get("StatusEnableFailed");
    }
}
