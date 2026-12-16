using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;

namespace TraysFuneral.Screenshots;

/// <summary>Fixed tray apps for screenshots. Ending and starting only flip the flag.</summary>
internal sealed class SampleTrayAppService : ITrayAppService
{
    private static readonly (string Name, string Process, string Path)[] Apps =
    [
        ("OneDrive", "OneDrive", @"C:\Program Files\Microsoft OneDrive\OneDrive.exe"),
        ("Steam", "steam", @"C:\Program Files (x86)\Steam\steam.exe"),
        ("Discord", "Discord", @"C:\Users\Karim\AppData\Local\Discord\app-1.0.9175\Discord.exe"),
        ("Spotify", "Spotify", @"C:\Users\Karim\AppData\Roaming\Spotify\Spotify.exe"),
        ("Microsoft Teams", "ms-teams", @"C:\Program Files\WindowsApps\MSTeams\ms-teams.exe"),
        ("NVIDIA Broadcast", "NVIDIA Broadcast", @"C:\Program Files\NVIDIA Corporation\NVIDIA Broadcast\NVIDIA Broadcast.exe"),
    ];

    public Task<IReadOnlyList<TrayApp>> ScanAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TrayApp>>(Apps
            .Select((a, i) => new TrayApp { Pid = 4100 + i, ProcessName = a.Process, Name = a.Name, ExePath = a.Path, IsRunning = i != 3 })
            .ToList());

    public Task<bool> EndAsync(TrayApp app, CancellationToken cancellationToken = default) => Task.FromResult(true);

    public Task<bool> StartAsync(TrayApp app, CancellationToken cancellationToken = default) => Task.FromResult(true);
}

/// <summary>Fixed startup entries for screenshots. Changes are not saved.</summary>
internal sealed class SampleStartupService(ILocalizer text) : IStartupService
{
    public Task<IReadOnlyList<StartupEntry>> LoadAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<StartupEntry>>((StartupEntry[])
        [
            Entry("OneDrive", @"""C:\Program Files\Microsoft OneDrive\OneDrive.exe"" /background", StartupLocation.UserRun, true, true),
            Entry("Steam", @"""C:\Program Files (x86)\Steam\steam.exe"" -silent", StartupLocation.UserRun, false, true),
            Entry("Discord", @"C:\Users\Karim\AppData\Local\Discord\Update.exe --processStart Discord.exe", StartupLocation.UserRun, true, true),
            Entry("Spotify", @"C:\Users\Karim\AppData\Roaming\Spotify\Spotify.exe --autostart", StartupLocation.UserFolder, false, true),
            Entry("Windows Security", @"%windir%\system32\SecurityHealthSystray.exe", StartupLocation.MachineRun, true, false, "LocationProtected"),
            Entry("RtkAudUService", @"""C:\Windows\System32\DriverStore\RtkAudUService64.exe"" -background", StartupLocation.MachineRun, true, false, "LocationProtected"),
        ]);

    public Task<bool> SetEnabledAsync(StartupEntry entry, bool enabled, CancellationToken cancellationToken = default)
        => Task.FromResult(entry.CanChange);

    private StartupEntry Entry(string name, string command, StartupLocation location, bool enabled, bool canChange, string? noteKey = null) => new()
    {
        Name = name,
        ValueName = name,
        Command = command,
        Location = location,
        CanChange = canChange,
        IsEnabled = enabled,
        Note = text.Get(noteKey ?? (location == StartupLocation.UserRun ? "LocationUserRun" : "LocationUserFolder")),
    };
}
