using System.Globalization;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;

namespace TraysFuneral.Screenshots;

/// <summary>Fixed tray apps for screenshots. Ending and starting only flip the flag; clicks do nothing.</summary>
internal sealed class SampleTrayAppService : ITrayAppService
{
    private const long Megabyte = 1024 * 1024;

    private static readonly (string Name, string Process, string Path, long Memory, int Processes)[] Apps =
    [
        ("OneDrive", "OneDrive", @"C:\Program Files\Microsoft OneDrive\OneDrive.exe", 96 * Megabyte, 1),
        ("Steam", "steam", @"C:\Program Files (x86)\Steam\steam.exe", 214 * Megabyte, 3),
        ("Discord", "Discord", @"C:\Users\Karim\AppData\Local\Discord\app-1.0.9175\Discord.exe", 1210 * Megabyte, 6),
        ("Spotify", "Spotify", @"C:\Users\Karim\AppData\Roaming\Spotify\Spotify.exe", 0, 0),
        ("Microsoft Teams", "ms-teams", @"C:\Program Files\WindowsApps\MSTeams\ms-teams.exe", 388 * Megabyte, 4),
        ("NVIDIA Broadcast", "NVIDIA Broadcast", @"C:\Program Files\NVIDIA Corporation\NVIDIA Broadcast\NVIDIA Broadcast.exe", 142 * Megabyte, 1),
    ];

    public Task<IReadOnlyList<TrayApp>> ScanAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TrayApp>>(Apps
            .Select((a, i) => new TrayApp
            {
                Pid = 4100 + i,
                ProcessName = a.Process,
                Name = a.Name,
                ExePath = a.Path,
                IsRunning = i != 3,
                MemoryBytes = i != 3 ? a.Memory : null,
                ProcessCount = a.Processes,
            })
            .ToList());

    public Task<bool> EndAsync(TrayApp app, CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task<bool> StartAsync(TrayApp app, CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task<RestartResult> RestartAsync(TrayApp app, CancellationToken cancellationToken = default) => Task.FromResult(RestartResult.Restarted);

    public Task<bool> ClickIconAsync(TrayApp app, TrayClick click, CancellationToken cancellationToken = default) => Task.FromResult(false);
}

/// <summary>Fixed processes for the memory page in screenshots.</summary>
internal sealed class SampleProcessHost : IProcessHost
{
    private const long Megabyte = 1024 * 1024;

    /// <summary>The system the sample processes run on.</summary>
    public static SystemContext System { get; } = new(1, 1, @"C:\Windows");

    private static readonly DateTime Started = new(2026, 12, 16, 9, 0, 0, DateTimeKind.Local);

    private static readonly (string Name, string Path, string Description, long[] Memory)[] Programs =
    [
        ("chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe", "Google Chrome", [610, 420, 233, 188, 96, 64, 41]),
        ("Discord", @"C:\Users\Karim\AppData\Local\Discord\app-1.0.9175\Discord.exe", "Discord", [402, 360, 211, 140, 61, 36]),
        ("Code", @"C:\Users\Karim\AppData\Local\Programs\Microsoft VS Code\Code.exe", "Visual Studio Code", [380, 220, 150, 90]),
        ("ms-teams", @"C:\Program Files\WindowsApps\MSTeams\ms-teams.exe", "Microsoft Teams", [210, 120, 58]),
        ("steam", @"C:\Program Files (x86)\Steam\steam.exe", "Steam", [120, 64, 30]),
        ("OneDrive", @"C:\Program Files\Microsoft OneDrive\OneDrive.exe", "Microsoft OneDrive", [96]),
        ("NVIDIA Broadcast", @"C:\Program Files\NVIDIA Corporation\NVIDIA Broadcast\NVIDIA Broadcast.exe", "NVIDIA Broadcast", [142]),
    ];

    public IReadOnlyList<ProcessSnapshot> ListProcesses()
        => Programs
            .SelectMany((p, i) => p.Memory.Select((m, j) => new ProcessSnapshot(5000 + (i * 20) + j, p.Name, 1, p.Path, Started.AddSeconds(j), m * Megabyte)))
            .ToList();

    public ProcessSnapshot? TryGetProcess(int pid) => ListProcesses().FirstOrDefault(p => p.Pid == pid);

    public Task<bool> KillAsync(ProcessSnapshot target, TimeSpan timeout, CancellationToken cancellationToken) => Task.FromResult(true);

    public ProcessSnapshot? Start(string exePath) => null;

    public string? GetFileDescription(string exePath)
        => Programs.FirstOrDefault(p => string.Equals(p.Path, exePath, StringComparison.OrdinalIgnoreCase)).Description;
}

/// <summary>Opens nothing, for screenshots.</summary>
internal sealed class SampleShellService : IShellService
{
    public bool ShowInFolder(string filePath) => false;
}

/// <summary>Settings in memory, with Steam pinned, so screenshots never read or write the real settings file.</summary>
internal sealed class SampleSettingsFile : ISettingsFile
{
    private string? _text = """{ "Pinned": [ { "ExePath": "C:\\Program Files (x86)\\Steam\\steam.exe", "Name": "Steam" } ] }""";

    public string? Read() => _text;

    public void Write(string text) => _text = text;
}

/// <summary>Icon records in memory, so "Show all icons" can be drawn on and off without touching the registry.</summary>
internal sealed class SampleNotifyIconStore : INotifyIconStore
{
    private readonly Dictionary<string, int?> _promoted = new() { ["1"] = 1, ["2"] = 0, ["3"] = null };

    public bool HasPerIconSettings => true;

    public event EventHandler? Changed
    {
        add { }
        remove { }
    }

    public IReadOnlyList<NotifyIconRecord> ReadIcons()
        => _promoted.Select(p => new NotifyIconRecord(p.Key, null, null, 0, null, p.Value)).ToList();

    public void WritePromoted(string id, int? value) => _promoted[id] = value;

    public int? ReadAutoTray() => null;

    public void WriteAutoTray(int? value)
    {
    }
}

/// <summary>Keeps nothing awake, for screenshots.</summary>
internal sealed class SampleKeepAwake : IKeepAwake
{
    public void Set(bool on)
    {
    }
}

/// <summary>Opens nothing, for screenshots.</summary>
internal sealed class SampleLauncher : ISystemLauncher
{
    public bool Launch(SystemTool tool) => false;
}

/// <summary>Reports "off", for screenshots.</summary>
internal sealed class SampleSelfStartup : ISelfStartup
{
    private SelfStartupState _state = SelfStartupState.Disabled;

    public Task<SelfStartupState> GetStateAsync() => Task.FromResult(_state);

    public Task<SelfStartupState> SetAsync(bool enabled)
    {
        _state = enabled ? SelfStartupState.Enabled : SelfStartupState.Disabled;
        return Task.FromResult(_state);
    }
}

/// <summary>Accepts any shortcut and never fires, for screenshots.</summary>
internal sealed class SampleHotkeyRegistrar : IHotkeyRegistrar
{
    public event EventHandler? Pressed
    {
        add { }
        remove { }
    }

    public bool TryRegister(Hotkey hotkey) => true;

    public void Unregister()
    {
    }
}

/// <summary>Fixed startup entries for screenshots. Changes are not saved.</summary>
internal sealed class SampleStartupService(ILocalizer text) : IStartupService
{
    public Task<IReadOnlyList<StartupEntry>> LoadAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<StartupEntry>>((StartupEntry[])
        [
            Entry("OneDrive", @"""C:\Program Files\Microsoft OneDrive\OneDrive.exe"" /background", StartupLocation.UserRun, true, true),
            Entry("Steam", @"""C:\Program Files (x86)\Steam\steam.exe"" -silent", StartupLocation.UserRun, false, true, disabledAt: new DateTime(2026, 12, 3, 9, 30, 0, DateTimeKind.Utc)),
            Entry("Discord", @"C:\Users\Karim\AppData\Local\Discord\Update.exe --processStart Discord.exe", StartupLocation.UserRun, true, true),
            Entry("Spotify", @"C:\Users\Karim\AppData\Roaming\Spotify\Spotify.exe --autostart", StartupLocation.UserFolder, false, true, disabledAt: new DateTime(2026, 11, 20, 18, 0, 0, DateTimeKind.Utc)),
            Entry("Windows Security", @"%windir%\system32\SecurityHealthSystray.exe", StartupLocation.MachineRun, true, false, "LocationProtected"),
            Entry("RtkAudUService", @"""C:\Windows\System32\DriverStore\RtkAudUService64.exe"" -background", StartupLocation.MachineRun, true, false, "LocationProtected"),
        ]);

    public Task<bool> SetEnabledAsync(StartupEntry entry, bool enabled, CancellationToken cancellationToken = default)
        => Task.FromResult(entry.CanChange);

    private StartupEntry Entry(string name, string command, StartupLocation location, bool enabled, bool canChange,
        string? noteKey = null, DateTime? disabledAt = null)
    {
        return new StartupEntry
        {
            Name = name,
            ValueName = name,
            Command = command,
            Location = location,
            CanChange = canChange,
            IsEnabled = enabled,
            DisabledAt = disabledAt,
            DisabledOn = disabledAt is { } date ? date.ToLocalTime().ToString("d", CultureInfo.CurrentCulture) : "",
            Note = text.Get(noteKey ?? (location == StartupLocation.UserRun ? "LocationUserRun" : "LocationUserFolder")),
        };
    }
}

/// <summary>An installed copy at 0.1.0 with 0.1.1 downloaded, so the Updates section shows its notes and Restart to update.</summary>
internal sealed class SampleUpdater : IUpdater
{
    private const string Notes = """
        ### Fixed
        - A second start opens the hub of the copy that runs, instead of adding a second tray icon.

        ### Changed
        - Settings shows a new version's release notes before you restart.
        """;

    public UpdaterKind Kind => UpdaterKind.Installed;

    public string CurrentVersion => "0.1.0";

    public UpdateRelease? Pending { get; } = new("0.1.1", Notes);

    public Task<UpdateRelease?> CheckAsync(bool includePrereleases, CancellationToken cancellationToken)
        => Task.FromResult(Pending);

    public Task DownloadAsync(UpdateRelease release, Action<int> progress, CancellationToken cancellationToken)
        => Task.CompletedTask;

    public void InstallOnExit(UpdateRelease release)
    {
    }
}

/// <summary>An unmetered connection.</summary>
internal sealed class SampleNetworkStatus : INetworkStatus
{
    public NetworkState Current => NetworkState.Unrestricted;
}
