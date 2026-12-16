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
/// The startup page: lists startup entries and enables or disables this user's ones.
/// Disabling asks first; nothing changes unless the user confirms. Bulk actions only touch the entries the list shows.
/// </summary>
public sealed partial class StartupViewModel : ObservableObject
{
    private readonly IStartupService _service;
    private readonly IDialogService _dialogs;
    private readonly ILocalizer _text;
    private readonly IShellService _shell;
    private readonly List<StartupEntry> _all = [];
    private string _statusText;
    private bool _loaded;

    /// <summary>Creates the view model.</summary>
    public StartupViewModel(IStartupService service, IDialogService dialogs, ILocalizer text, IShellService shell)
    {
        _service = service;
        _dialogs = dialogs;
        _text = text;
        _shell = shell;
        _statusText = text.Get("StatusReady");
    }

    /// <summary>Gets the entries the list shows: the last load, narrowed by <see cref="FilterText"/>.</summary>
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

    /// <summary>Gets whether the load found entries but none matches the search box.</summary>
    [ObservableProperty]
    public partial bool NoMatches { get; private set; }

    /// <summary>Gets whether the list is being read, so the page shows a progress bar instead of a stale or empty list.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Gets whether the last load failed, so the page can say so instead of showing a blank list.</summary>
    [ObservableProperty]
    public partial bool LoadFailed { get; private set; }

    /// <summary>Gets or sets the search box text. Matches the name, the command and the note.</summary>
    [ObservableProperty]
    public partial string FilterText { get; set; } = "";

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

    /// <summary>Loads every startup entry again.</summary>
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
        StatusText = _text.Get("StatusLoadingStartup");
        if (await LoadAsync())
            StatusText = _text.Format("StatusStartupFound", _all.Count);
    }

    /// <summary>Selects every entry shown that this app may change, or clears the selection when all are selected.</summary>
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

    /// <summary>Opens the folder of the program or shortcut the entry starts, with the file selected.</summary>
    [RelayCommand]
    private async Task OpenFileLocationAsync(StartupEntry? entry)
    {
        if (entry is null)
            return;

        var path = entry.FilePath;
        var opened = path is not null && WindowsPath.IsFullPath(path) && await Task.Run(() => _shell.ShowInFolder(path));
        if (!opened)
            StatusText = _text.Format("StatusOpenLocationFailed", entry.Name);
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
        LoadFailed = false;
        _loaded = false;
        _all.Clear();
        ApplyView();
        try
        {
            _all.AddRange(await _service.LoadAsync());
            _loaded = true;
            ApplyView();
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Debug.WriteLine($"Loading startup entries failed: {ex.Message}");
            LoadFailed = true;
            ApplyView();
            StatusText = _text.Get("StatusStartupFailed");
            return false;
        }
    }

    /// <summary>Rebuilds <see cref="Entries"/> from the last load and the search box.</summary>
    private void ApplyView()
    {
        var list = _all.Where(e => ListFilter.Matches(FilterText, e.Name, e.Command, e.Note)).ToList();

        // Nothing hidden by the search box stays selected, so a bulk action never touches an entry the user cannot see.
        foreach (var hidden in _all.Except(list))
            hidden.IsSelected = false;

        Entries.Clear();
        foreach (var entry in list)
            Entries.Add(entry);

        IsEmpty = _loaded && _all.Count == 0;
        NoMatches = _all.Count > 0 && list.Count == 0;
    }
}
