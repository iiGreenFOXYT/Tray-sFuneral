using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Presentation;
using TraysFuneral.Core.Services;

namespace TraysFuneral.Core.ViewModels;

/// <summary>
/// The Updates section of the settings page: the version that runs, Check for updates, automatic checks on or off,
/// Stable or Pre-release, what the updater is doing, the new version's release notes and Restart to update.
/// One instance per flyout; dispose it when the flyout closes, so the long-lived service lets it go.
/// </summary>
public sealed partial class UpdatesViewModel : ObservableObject, IDisposable
{
    private readonly UpdateService _service;
    private readonly ILocalizer _text;
    private readonly SynchronizationContext? _context;
    private bool _loading;

    /// <summary>Creates the view model on the UI thread; service events are passed back to that thread.</summary>
    public UpdatesViewModel(UpdateService service, ILocalizer text)
    {
        _service = service;
        _text = text;
        _context = SynchronizationContext.Current;
        StatusText = "";
        NotesHeader = "";
        NotesText = "";

        _loading = true;
        AutomaticChecks = service.AutomaticChecks;
        ChannelIndex = (int)service.Channel;
        _loading = false;

        service.Changed += OnServiceChanged;
        Refresh();
    }

    /// <summary>Gets whether this copy updates itself, so the switches and buttons show.</summary>
    public bool IsAvailable => _service.Kind == UpdaterKind.Installed;

    /// <summary>Gets whether this copy does not update itself, so the line that says why shows.</summary>
    public bool IsUnavailable => !IsAvailable;

    /// <summary>Gets the line with the version that runs.</summary>
    public string VersionText => _text.Format("UpdateVersion", _service.CurrentVersion);

    /// <summary>Gets why this copy does not update itself, or an empty string when it does.</summary>
    public string UnavailableNote => _service.Kind switch
    {
        UpdaterKind.Store => _text.Get("UpdateNoteStore"),
        UpdaterKind.NotInstalled => _text.Get("UpdateNoteNotInstalled"),
        _ => "",
    };

    /// <summary>Gets or sets whether the app checks by itself.</summary>
    [ObservableProperty]
    public partial bool AutomaticChecks { get; set; }

    /// <summary>Gets or sets the channel as an index: 0 Stable, 1 Pre-release.</summary>
    [ObservableProperty]
    public partial int ChannelIndex { get; set; }

    /// <summary>Gets the line that says what the updater is doing or found.</summary>
    [ObservableProperty]
    public partial string StatusText { get; private set; }

    /// <summary>Gets whether a check or download is running, so the progress bar shows.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckCommand))]
    public partial bool IsBusy { get; private set; }

    /// <summary>Gets whether the progress is unknown (checking) rather than a percentage (downloading).</summary>
    [ObservableProperty]
    public partial bool IsIndeterminate { get; private set; }

    /// <summary>Gets the download's progress, 0 to 100.</summary>
    [ObservableProperty]
    public partial double Progress { get; private set; }

    /// <summary>Gets whether a downloaded update waits, so "Restart to update" shows.</summary>
    [ObservableProperty]
    public partial bool CanRestart { get; private set; }

    /// <summary>Gets the heading over the release notes: the new version, or the version that runs.</summary>
    [ObservableProperty]
    public partial string NotesHeader { get; private set; }

    /// <summary>Gets the release notes as plain text.</summary>
    [ObservableProperty]
    public partial string NotesText { get; private set; }

    /// <summary>Gets whether there are release notes to show.</summary>
    [ObservableProperty]
    public partial bool HasNotes { get; private set; }

    /// <summary>Gets the work started by the last button, so tests can wait for it.</summary>
    internal Task Pending { get; private set; } = Task.CompletedTask;

    /// <inheritdoc />
    public void Dispose() => _service.Changed -= OnServiceChanged;

    partial void OnAutomaticChecksChanged(bool value)
    {
        if (!_loading)
            _service.AutomaticChecks = value;
    }

    partial void OnChannelIndexChanged(int value)
    {
        if (!_loading)
            _service.Channel = Enum.IsDefined((UpdateChannel)value) ? (UpdateChannel)value : UpdateChannel.Stable;
    }

    /// <summary>Checks now, on any connection, and downloads a newer version if there is one.</summary>
    [RelayCommand(CanExecute = nameof(CanCheck))]
    private Task CheckAsync()
    {
        Pending = Task.Run(() => _service.CheckNowAsync());
        return Pending;
    }

    private bool CanCheck() => IsAvailable && !IsBusy;

    /// <summary>Exits, installs the downloaded update and starts the new version.</summary>
    [RelayCommand]
    private void Restart() => _service.RestartToUpdate();

    private void OnServiceChanged(object? sender, EventArgs e)
    {
        if (_context is null)
            Refresh();
        else
            _context.Post(_ => Refresh(), null);
    }

    private void Refresh()
    {
        var release = _service.Release;
        var status = _service.Status;
        IsBusy = status is UpdateStatus.Checking or UpdateStatus.Downloading;
        IsIndeterminate = status == UpdateStatus.Checking || (status == UpdateStatus.Downloading && _service.Progress == 0);
        Progress = _service.Progress;
        CanRestart = status == UpdateStatus.ReadyToRestart;

        StatusText = status switch
        {
            UpdateStatus.Checking => _text.Get("UpdateChecking"),
            UpdateStatus.UpToDate => _text.Format("UpdateUpToDate", LastCheckText()),
            UpdateStatus.Downloading => _text.Format("UpdateDownloading", release?.Version ?? "", _service.Progress),
            UpdateStatus.ReadyToRestart => _text.Format("UpdateReady", release?.Version ?? ""),
            UpdateStatus.Failed when release is not null => _text.Format("UpdateDownloadFailed", release.Version),
            UpdateStatus.Failed => _text.Get("UpdateCheckFailed"),
            UpdateStatus.Offline => _text.Get("UpdateOffline"),
            UpdateStatus.Idle when _service.LastCheck is not null => _text.Format("UpdateLastChecked", LastCheckText()),
            _ => "",
        };

        // The new version's notes while one is found; otherwise the notes of the version that runs, if it came as an update.
        var notes = status is UpdateStatus.Downloading or UpdateStatus.ReadyToRestart && release is not null
            ? (release.Version, release.Notes)
            : (Version: _service.CurrentVersion, Notes: _service.CurrentVersionNotes ?? "");
        NotesText = ReleaseNotes.ToPlainText(notes.Notes);
        HasNotes = IsAvailable && NotesText.Length > 0;
        NotesHeader = _text.Format("UpdateNotesHeader", notes.Version);
    }

    private string LastCheckText()
        => _service.LastCheck is { } last
            ? last.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)
            : "";
}
