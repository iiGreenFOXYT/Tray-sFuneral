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
/// The memory page: the apps using the most memory right now, with every process of an app added up, and End task for
/// a whole app after the user confirms.
/// </summary>
public sealed partial class MemoryViewModel : ObservableObject
{
    /// <summary>How many apps the page lists.</summary>
    public const int Count = 10;

    private readonly MemoryService _service;
    private readonly IDialogService _dialogs;
    private readonly ILocalizer _text;
    private readonly IShellService _shell;
    private string _statusText;

    /// <summary>Creates the view model.</summary>
    public MemoryViewModel(MemoryService service, IDialogService dialogs, ILocalizer text, IShellService shell)
    {
        _service = service;
        _dialogs = dialogs;
        _text = text;
        _shell = shell;
        _statusText = text.Get("StatusReady");
    }

    /// <summary>Gets the apps, the largest first.</summary>
    public ObservableCollection<MemoryGroup> Groups { get; } = [];

    /// <summary>Gets the line under the list that says what just happened.</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>Gets whether the list is being read, so the page shows a progress bar instead of a stale or empty list.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>Gets whether the last read failed.</summary>
    [ObservableProperty]
    public partial bool LoadFailed { get; private set; }

    /// <summary>Reads the list again.</summary>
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
        StatusText = _text.Get("StatusReadingMemory");
        LoadFailed = false;
        try
        {
            var groups = await _service.ReadTopAsync(Count);
            Groups.Clear();
            foreach (var group in groups)
            {
                Groups.Add(new MemoryGroup
                {
                    Name = group.Name,
                    ExePath = group.ExePath,
                    MemoryBytes = group.MemoryBytes,
                    Processes = group.Processes,
                    Detail = DetailFor(group),
                });
            }

            StatusText = _text.Get("StatusMemoryRead");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Debug.WriteLine($"Reading memory use failed: {ex.Message}");
            Groups.Clear();
            LoadFailed = true;
            StatusText = _text.Get("StatusMemoryFailed");
        }
    }

    /// <summary>Ends every process of an app after the user confirms, then reads the list again.</summary>
    [RelayCommand]
    private async Task EndGroupAsync(MemoryGroup? group)
    {
        if (group is null)
            return;

        var request = ConfirmRequest.For(_text, "ConfirmEndAppTitle", "ConfirmEndMessage", "ConfirmEndButton", [$"{group.Name} ({group.Detail})"]);
        if (!await _dialogs.ConfirmAsync(request))
            return;

        var ended = await _service.EndAsync(group);
        await RefreshAsync();
        StatusText = ended == group.ProcessCount
            ? _text.Format("StatusEndedOne", group.Name)
            : _text.Format("StatusEndOneFailed", group.Name);
    }

    /// <summary>Opens the app's folder in File Explorer with its program selected.</summary>
    [RelayCommand]
    private async Task OpenFileLocationAsync(MemoryGroup? group)
    {
        if (group is null)
            return;

        var path = group.ExePath;
        if (!(WindowsPath.IsFullPath(path) && await Task.Run(() => _shell.ShowInFolder(path))))
            StatusText = _text.Format("StatusOpenLocationFailed", group.Name);
    }

    private string DetailFor(MemoryGroup group)
        => _text.Format("MemoryDetail", MemoryFormat.Format(group.MemoryBytes, _text), _text.Format(Plural.Key("ProcessCount", group.ProcessCount), group.ProcessCount));
}
