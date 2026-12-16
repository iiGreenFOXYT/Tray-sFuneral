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

        TrayWindow = new MainWindow(AppServices.CreateDefault());
    }
}
