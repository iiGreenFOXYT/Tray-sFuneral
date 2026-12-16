using Microsoft.UI.Xaml;
using Microsoft.Windows.Globalization;
using TraysFuneral.Platform;
using TraysFuneral.Screenshots;

namespace TraysFuneral;

/// <summary>
/// The app. It has no main window of its own; it lives in the notification area.
/// </summary>
public partial class App : Application
{
    /// <summary>More UI errors than this within <see cref="CrashWindow"/> and the app stops instead of carrying on.</summary>
    private const int CrashesTolerated = 3;
    private static readonly TimeSpan CrashWindow = TimeSpan.FromMinutes(1);

    private readonly Queue<DateTime> _recentCrashes = new();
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
        else
        {
            UnhandledException += OnUnhandledException;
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

        AppLog.Info("Started.");
        TrayWindow = new MainWindow(AppServices.CreateDefault(), Program.Instance);
    }

    /// <summary>
    /// An error that reached the UI thread: written to a crash report. The tray icon stays, because each flyout is a new
    /// window and the next one starts clean; only errors that keep coming stop the app.
    /// </summary>
    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        AppLog.WriteCrash($"UI thread: {e.Message}", e.Exception);

        var now = DateTime.UtcNow;
        _recentCrashes.Enqueue(now);
        while (_recentCrashes.Count > 0 && now - _recentCrashes.Peek() > CrashWindow)
            _recentCrashes.Dequeue();
        e.Handled = _recentCrashes.Count <= CrashesTolerated;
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
