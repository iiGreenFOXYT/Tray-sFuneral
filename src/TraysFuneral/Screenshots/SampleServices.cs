using System.Globalization;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;

namespace TraysFuneral.Screenshots;

/// <summary>Fixed tray apps for screenshots. Ending and starting only flip the flag.</summary>
internal sealed class SampleTrayAppService : ITrayAppService
{
    private const long Megabyte = 1024 * 1024;

    private static readonly (string Name, string Process, string Path, long Memory)[] Apps =
    [
        ("OneDrive", "OneDrive", @"C:\Program Files\Microsoft OneDrive\OneDrive.exe", 96 * Megabyte),
        ("Steam", "steam", @"C:\Program Files (x86)\Steam\steam.exe", 214 * Megabyte),
        ("Discord", "Discord", @"C:\Users\Karim\AppData\Local\Discord\app-1.0.9175\Discord.exe", 1210 * Megabyte),
        ("Spotify", "Spotify", @"C:\Users\Karim\AppData\Roaming\Spotify\Spotify.exe", 0),
        ("Microsoft Teams", "ms-teams", @"C:\Program Files\WindowsApps\MSTeams\ms-teams.exe", 388 * Megabyte),
        ("NVIDIA Broadcast", "NVIDIA Broadcast", @"C:\Program Files\NVIDIA Corporation\NVIDIA Broadcast\NVIDIA Broadcast.exe", 142 * Megabyte),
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
            })
            .ToList());

    public Task<bool> EndAsync(TrayApp app, CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task<bool> StartAsync(TrayApp app, CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task<RestartResult> RestartAsync(TrayApp app, CancellationToken cancellationToken = default) => Task.FromResult(RestartResult.Restarted);
}

/// <summary>Opens nothing, for screenshots.</summary>
internal sealed class SampleShellService : IShellService
{
    public bool ShowInFolder(string filePath) => false;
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
        var where = text.Get(noteKey ?? (location == StartupLocation.UserRun ? "LocationUserRun" : "LocationUserFolder"));
        return new StartupEntry
        {
            Name = name,
            ValueName = name,
            Command = command,
            Location = location,
            CanChange = canChange,
            IsEnabled = enabled,
            DisabledAt = disabledAt,
            Note = disabledAt is { } date
                ? text.Format("NoteDisabledOn", where, date.ToLocalTime().ToString("d", CultureInfo.CurrentCulture))
                : where,
        };
    }
}
