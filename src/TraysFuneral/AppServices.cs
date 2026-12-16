using System.Diagnostics;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Safety;
using TraysFuneral.Core.Services;
using TraysFuneral.Core.ViewModels;
using TraysFuneral.Platform;
using TraysFuneral.Screenshots;

namespace TraysFuneral;

/// <summary>
/// The composition root: the one place that picks an implementation for each interface. One instance lives as long
/// as the app; each flyout gets fresh view models from <see cref="CreateShell"/>.
/// </summary>
public sealed class AppServices
{
    private AppServices(
        ILocalizer text,
        ITrayAppService trayApps,
        IStartupService startup,
        IShellService shell,
        MemoryService memory,
        SettingsService settings,
        INotifyIconStore iconSettings,
        IKeepAwake keepAwake,
        ISystemLauncher launcher,
        ISelfStartup selfStartup,
        IUpdater updater,
        INetworkStatus network)
    {
        Text = text;
        TrayApps = trayApps;
        Startup = startup;
        Shell = shell;
        Memory = memory;
        Settings = settings;
        ShowAllIcons = new ShowAllIconsService(iconSettings, settings);
        KeepAwake = new KeepAwakeService(keepAwake);
        Launcher = launcher;
        SelfStartup = selfStartup;
        Updates = new UpdateService(updater, network, settings);
    }

    /// <summary>Gets the localizer the views share.</summary>
    public ILocalizer Text { get; }

    /// <summary>Gets the tray apps service.</summary>
    public ITrayAppService TrayApps { get; }

    /// <summary>Gets the startup apps service.</summary>
    public IStartupService Startup { get; }

    /// <summary>Gets File Explorer.</summary>
    public IShellService Shell { get; }

    /// <summary>Gets the memory page's service.</summary>
    public MemoryService Memory { get; }

    /// <summary>Gets the saved settings.</summary>
    public SettingsService Settings { get; }

    /// <summary>Gets the "Show all icons" switch.</summary>
    public ShowAllIconsService ShowAllIcons { get; }

    /// <summary>Gets the "Keep awake" switch.</summary>
    public KeepAwakeService KeepAwake { get; }

    /// <summary>Gets the launcher for Windows tools.</summary>
    public ISystemLauncher Launcher { get; }

    /// <summary>Gets starting with Windows.</summary>
    public ISelfStartup SelfStartup { get; }

    /// <summary>Gets the updater: automatic checks, Check for updates and Restart to update.</summary>
    public UpdateService Updates { get; }

    /// <summary>Gets the global shortcut, once <see cref="UseHotkeys"/> has given it a window.</summary>
    public HotkeyService? Hotkeys { get; private set; }

    /// <summary>Builds the services that talk to Windows.</summary>
    public static AppServices CreateDefault()
    {
        var guard = new ProcessGuard(CurrentSystem());
        var text = ResourceLocalizer.Default;
        var processes = new WindowsProcessHost();
        var shell = new WindowsTrayShell();
        var icons = new UiaTrayIconSource(shell);
        var iconSettings = new RegistryNotifyIconStore();
        return new AppServices(
            text,
            new TrayAppService(icons, processes, guard, shell, iconSettings, icons),
            new StartupService(new RegistryStartupStore(), guard, text),
            new ExplorerShellService(),
            new MemoryService(processes, guard),
            new SettingsService(new LocalSettingsFile()),
            iconSettings,
            new ExecutionStateKeepAwake(),
            new WindowsSystemLauncher(),
            new WindowsSelfStartup(),
            CreateUpdater(),
            new WindowsNetworkStatus());
    }

    /// <summary>Velopack in unpackaged builds; nothing in the Store build, which the Store updates.</summary>
    private static IUpdater CreateUpdater()
    {
#if UPDATER
        return WindowsSelfStartup.IsPackaged() ? new NoUpdater(UpdaterKind.Store) : new VelopackUpdater();
#else
        return new NoUpdater(UpdaterKind.Store);
#endif
    }

    /// <summary>Builds services with fixed sample data, for screenshots. Nothing on the PC is read or changed.</summary>
    internal static AppServices CreateSample()
    {
        var text = ResourceLocalizer.Default;
        var processes = new SampleProcessHost();
        var services = new AppServices(
            text,
            new SampleTrayAppService(),
            new SampleStartupService(text),
            new SampleShellService(),
            new MemoryService(processes, new ProcessGuard(SampleProcessHost.System)),
            new SettingsService(new SampleSettingsFile()),
            new SampleNotifyIconStore(),
            new SampleKeepAwake(),
            new SampleLauncher(),
            new SampleSelfStartup(),
            new SampleUpdater(),
            new SampleNetworkStatus());
        services.UseHotkeys(new SampleHotkeyRegistrar());
        return services;
    }

    /// <summary>Registers the saved global shortcut through <paramref name="registrar"/>.</summary>
    /// <returns>False when another app already has it.</returns>
    public bool UseHotkeys(IHotkeyRegistrar registrar)
    {
        Hotkeys = new HotkeyService(registrar, Settings);
        return Hotkeys.RegisterSaved();
    }

    /// <summary>Builds the view model for one flyout window.</summary>
    public ShellViewModel CreateShell(IDialogService dialogs)
        => new(
            new TrayAppsViewModel(TrayApps, dialogs, Text, Shell, new HubServices(Settings, ShowAllIcons, KeepAwake, Launcher)),
            new StartupViewModel(Startup, dialogs, Text, Shell),
            dialogs,
            Text,
            new MemoryViewModel(Memory, dialogs, Text, Shell),
            Hotkeys is null ? null : new SettingsViewModel(Hotkeys, ShowAllIcons, SelfStartup, Launcher, Text, new UpdatesViewModel(Updates, Text)));

    private static SystemContext CurrentSystem()
    {
        using var current = Process.GetCurrentProcess();
        return new SystemContext(
            Environment.ProcessId,
            current.SessionId,
            Environment.GetFolderPath(Environment.SpecialFolder.Windows));
    }
}
