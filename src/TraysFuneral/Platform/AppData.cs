namespace TraysFuneral.Platform;

/// <summary>
/// Where the app keeps its own files: %LOCALAPPDATA%\TraysFuneralData (settings.json, logs\). Not
/// %LOCALAPPDATA%\TraysFuneral, because Setup.exe installs the app there and empties that folder when it installs again.
/// In the Store build Windows keeps the folder inside the package's own data, so uninstalling removes it.
/// </summary>
internal static class AppData
{
    private static readonly string LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    /// <summary>Gets the folder.</summary>
    public static string Folder { get; } = Path.Combine(LocalAppData, "TraysFuneralData");

    /// <summary>Gets the settings file.</summary>
    public static string SettingsFile { get; } = Path.Combine(Folder, "settings.json");

    /// <summary>
    /// Copies settings.json from where versions before 0.1.0 kept it, once, so pins, the shortcut and the icon values
    /// "Show all icons" must put back are not lost. The old file stays where it is.
    /// </summary>
    public static void BringOldSettings()
    {
        var old = Path.Combine(LocalAppData, "TraysFuneral", "settings.json");
        try
        {
            if (File.Exists(SettingsFile) || !File.Exists(old))
                return;

            Directory.CreateDirectory(Folder);
            File.Copy(old, SettingsFile);
            AppLog.Info("Copied settings.json from the old folder.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLog.Error("Could not copy the old settings", ex);
        }
    }
}
