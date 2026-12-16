using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using TraysFuneral.Platform;

namespace TraysFuneral;

/// <summary>
/// The entry point, in place of the one the XAML compiler writes (DISABLE_XAML_GENERATED_MAIN), so three things happen
/// before any window loads: Velopack handles its install, update and uninstall steps; crashes anywhere are written to
/// the log; and a second start hands over to the copy that already runs.
/// </summary>
public static class Program
{
    /// <summary>Gets this process's claim on the session, or null in screenshot and tray report runs.</summary>
    internal static SingleInstance? Instance { get; private set; }

    [STAThread]
    private static int Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => AppLog.WriteCrash("background thread", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            AppLog.Error("A background task failed and nothing waited for it", e.Exception);
            e.SetObserved();
        };

#if UPDATER
        // Velopack's install, update and uninstall steps run here and exit; a normal start returns at once. An update
        // that was downloaded but not installed is installed now, and the app starts again.
        Velopack.VelopackApp.Build()
            .OnBeforeUninstallFastCallback(_ => UninstallCleanup.Run())
            .Run();
#endif

        // Screenshot and tray report runs are tools, run beside a normal copy; they never claim the session.
        var tool = args.Contains("--screenshot") || args.Contains("--tray-report");
        if (!tool)
        {
            AppData.BringOldSettings();
            Instance = SingleInstance.TryClaim();
            if (Instance is null)
                return 0;
        }

        XamlCheckProcessRequirements();
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(_ =>
        {
            var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            new App();
        });

        Instance?.Dispose();
        return 0;
    }

    [DllImport("Microsoft.ui.xaml.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern void XamlCheckProcessRequirements();
}
