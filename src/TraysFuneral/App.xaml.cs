using Microsoft.UI.Xaml;

namespace TraysFuneral;

/// <summary>
/// The app. It has no main window of its own; it lives in the notification area.
/// </summary>
public partial class App : Application
{
    /// <summary>Creates the app.</summary>
    public App()
    {
        InitializeComponent();
    }

    /// <summary>Gets the hidden window that owns the tray icon. Kept here so it lives as long as the app.</summary>
    internal MainWindow? TrayWindow { get; private set; }

    /// <inheritdoc />
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        TrayWindow = new MainWindow(AppServices.CreateDefault());
    }
}
