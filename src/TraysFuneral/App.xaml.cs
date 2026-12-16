using Microsoft.UI.Xaml;
using Microsoft.Windows.Globalization;
using TraysFuneral.Screenshots;

namespace TraysFuneral;

/// <summary>
/// The app. It has no main window of its own; it lives in the notification area.
/// </summary>
public partial class App : Application
{
    private readonly ScreenshotRequest? _screenshot = ScreenshotRequest.Parse(Environment.GetCommandLineArgs());
    private readonly string? _trayReport = TrayReportPath(Environment.GetCommandLineArgs());

    /// <summary>Creates the app.</summary>
    public App()
    {
        if (_screenshot is not null)
        {
            UnhandledException += (_, e) => _screenshot.WriteError(e.Exception);

            // Both must be set before any resource or control loads.
            ApplicationLanguages.PrimaryLanguageOverride = _screenshot.Language;
            RequestedTheme = _screenshot.Theme;
        }

        InitializeComponent();
    }

    /// <summary>Gets the hidden window that owns the tray icon. Kept here so it lives as long as the app.</summary>
    internal MainWindow? TrayWindow { get; private set; }

    /// <inheritdoc />
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        if (_screenshot is not null)
        {
            ScreenshotRunner.Start(_screenshot);
            return;
        }

        if (_trayReport is not null)
        {
            _ = WriteTrayReportAsync(_trayReport);
            return;
        }

        TrayWindow = new MainWindow(AppServices.CreateDefault());
    }

    /// <summary>Reads <c>--tray-report &lt;file&gt;</c> from the command line.</summary>
    private static string? TrayReportPath(string[] args)
    {
        var at = Array.IndexOf(args, "--tray-report");
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
    }

    /// <summary>Writes what the app sees of the notification area, and what it lists, then exits. Changes nothing.</summary>
    private static async Task WriteTrayReportAsync(string path)
    {
        try
        {
            var services = AppServices.CreateDefault();
            string apps;
            try
            {
                var found = await services.TrayApps.ScanAsync();
                apps = string.Join(Environment.NewLine, found.Select(a =>
                    $"  {a.Name} | pid {a.Pid} | {a.ExePath} | control {a.CanControl} | icon {a.IconRef} | memory {a.MemoryBytes} in {a.ProcessCount}"));
                if (found.Count == 0)
                    apps = "  (none)";
            }
            catch (Exception ex)
            {
                apps = $"  scan failed: {ex}";
            }

            await Task.Run(() => Platform.TrayReport.Write(path, apps));
        }
        catch (Exception ex)
        {
            File.WriteAllText(path, ex.ToString());
        }
        finally
        {
            Current.Exit();
        }
    }
}
