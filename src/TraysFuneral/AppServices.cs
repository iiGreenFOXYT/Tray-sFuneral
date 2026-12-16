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
/// The composition root: the one place that picks an implementation for each interface.
/// </summary>
public sealed class AppServices(ITrayAppService trayApps, IStartupService startup, ILocalizer text, IShellService shell)
{
    /// <summary>Gets the localizer the views share.</summary>
    public ILocalizer Text { get; } = text;

    /// <summary>Builds the services that talk to Windows.</summary>
    public static AppServices CreateDefault()
    {
        var guard = new ProcessGuard(CurrentSystem());
        var text = ResourceLocalizer.Default;
        return new AppServices(
            new TrayAppService(new UiaTrayIconSource(), new WindowsProcessHost(), guard),
            new StartupService(new RegistryStartupStore(), guard, text),
            text,
            new ExplorerShellService());
    }

    /// <summary>Builds services with fixed sample data, for screenshots. Nothing on the PC is read or changed.</summary>
    internal static AppServices CreateSample()
    {
        var text = ResourceLocalizer.Default;
        return new AppServices(new SampleTrayAppService(), new SampleStartupService(text), text, new SampleShellService());
    }

    /// <summary>Builds the view model for one flyout window.</summary>
    public ShellViewModel CreateShell(IDialogService dialogs)
        => new(
            new TrayAppsViewModel(trayApps, dialogs, Text, shell),
            new StartupViewModel(startup, dialogs, Text, shell),
            dialogs,
            Text);

    private static SystemContext CurrentSystem()
    {
        using var current = Process.GetCurrentProcess();
        return new SystemContext(
            Environment.ProcessId,
            current.SessionId,
            Environment.GetFolderPath(Environment.SpecialFolder.Windows));
    }
}
