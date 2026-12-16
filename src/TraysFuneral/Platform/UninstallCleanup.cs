using TraysFuneral.Core.Models;
using TraysFuneral.Core.Services;

namespace TraysFuneral.Platform;

/// <summary>
/// Run by Velopack just before it removes the app (Settings, Apps, Uninstall). Puts back what the app changed in Windows:
/// every icon value "Show all icons" changed, and the app's own Run value for Start with Windows. Then removes the
/// app's settings and logs. Velopack allows 30 seconds; this takes well under one.
/// </summary>
internal static class UninstallCleanup
{
    /// <summary>Puts Windows back and removes the app's data. Never throws.</summary>
    public static void Run()
    {
        try
        {
            using var icons = new RegistryNotifyIconStore();
            var showAll = new ShowAllIconsService(icons, new SettingsService(new LocalSettingsFile()));
            if (showAll.IsOn)
                showAll.SetAsync(false).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            AppLog.Error("Uninstall: could not put the icon settings back", ex);
        }

        try
        {
            if (new WindowsSelfStartup().SetAsync(false).GetAwaiter().GetResult() == SelfStartupState.Enabled)
                AppLog.Error("Uninstall: the Run value for Start with Windows is still there");
        }
        catch (Exception ex)
        {
            AppLog.Error("Uninstall: could not remove Start with Windows", ex);
        }

        try
        {
            if (Directory.Exists(AppData.Folder))
                Directory.Delete(AppData.Folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A log file open in an editor, for example. The folder is small; leaving it does no harm.
        }
    }
}
