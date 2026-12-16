using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;

namespace TraysFuneral.Core.ViewModels;

/// <summary>
/// The startup page: lists startup entries and enables or disables this user's ones.
/// Disabling asks first; nothing changes unless the user confirms.
/// </summary>
public sealed partial class StartupViewModel : ObservableObject
{
    private readonly IStartupService _service;
    private readonly IDialogService _dialogs;
    private readonly ILocalizer _text;
    private string _statusText;

    /// <summary>Creates the view model.</summary>
    public StartupViewModel(IStartupService service, IDialogService dialogs, ILocalizer text)
    {
        _service = service;
        _dialogs = dialogs;
        _text = text;
        _statusText = text.Get("StatusReady");
    }

    /// <summary>Gets the entries from the last load.</summary>
    public ObservableCollection<StartupEntry> Entries { get; } = [];

    /// <summary>Gets the line under the list that says what just happened.</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>Gets whether the last load worked and found nothing, so the page can say so instead of showing a blank list.</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    /// <summary>Loads every startup entry again.</summary>
    [RelayCommand]
    private async Task RefreshAsync()
    {
        StatusText = _text.Get("StatusLoadingStartup");
        if (await LoadAsync())
            StatusText = _text.Format("StatusStartupFound", Entries.Count);
    }

    /// <summary>Selects every entry this app may change, or clears the selection when all are selected.</summary>
    [RelayCommand]
    private void ToggleSelectAll()
    {
        var changeable = Entries.Where(e => e.CanChange).ToList();
        var select = changeable.Any(e => !e.IsSelected);
        foreach (var entry in changeable)
            entry.IsSelected = select;
    }

    /// <summary>Disables the selected entries after the user confirms.</summary>
    [RelayCommand]
    private async Task DisableSelectedAsync()
    {
        var selected = Entries.Where(e => e.IsSelected && e.IsEnabled && e.CanChange).ToList();
        if (selected.Count == 0)
        {
            StatusText = _text.Get("StatusNothingSelected");
            return;
        }

        var request = ConfirmRequest.For(_text, "ConfirmDisableTitle", "ConfirmDisableMessage", "ConfirmDisableButton",
            selected.Select(e => e.Name).ToList());
        if (!await _dialogs.ConfirmAsync(request))
            return;

        await SetManyAsync(selected, enabled: false, "StatusDisabledCount", "StatusDisableFailed");
    }

    /// <summary>Enables the selected entries.</summary>
    [RelayCommand]
    private async Task EnableSelectedAsync()
    {
        var selected = Entries.Where(e => e.IsSelected && !e.IsEnabled && e.CanChange).ToList();
        if (selected.Count == 0)
        {
            StatusText = _text.Get("StatusNothingSelected");
            return;
        }

        await SetManyAsync(selected, enabled: true, "StatusEnabledCount", "StatusEnableFailed");
    }

    private async Task SetManyAsync(List<StartupEntry> entries, bool enabled, string doneKey, string failedKey)
    {
        var done = 0;
        foreach (var entry in entries)
        {
            if (await _service.SetEnabledAsync(entry, enabled))
                done++;
        }

        // Read back what Windows now has rather than trusting what we wrote.
        await LoadAsync();
        StatusText = done > 0 ? _text.Format(doneKey, done, entries.Count) : _text.Get(failedKey);
    }

    private async Task<bool> LoadAsync()
    {
        IsEmpty = false;
        Entries.Clear();
        try
        {
            foreach (var entry in await _service.LoadAsync())
                Entries.Add(entry);
            IsEmpty = Entries.Count == 0;
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Debug.WriteLine($"Loading startup entries failed: {ex.Message}");
            StatusText = _text.Get("StatusStartupFailed");
            return false;
        }
    }
}
