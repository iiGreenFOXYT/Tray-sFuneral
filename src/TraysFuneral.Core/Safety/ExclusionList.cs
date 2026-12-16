namespace TraysFuneral.Core.Safety;

/// <summary>
/// Decides which processes and startup entries the app may show or change.
/// Pure string checks only, so the tests can run on any OS.
/// </summary>
public static class ExclusionList
{
    /// <summary>
    /// Windows components. Never listed, never ended, never disabled at startup.
    /// Anything running from the Windows folder is also protected (see <see cref="IsInWindowsFolder"/>);
    /// this list covers the ones that can live elsewhere or that we must recognise by name alone.
    /// </summary>
    private static readonly HashSet<string> ProtectedProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "System", "Idle", "Registry", "MemCompression", "Secure System",
        "smss", "csrss", "wininit", "winlogon", "services", "lsass", "lsaiso",
        "svchost", "fontdrvhost", "dwm", "explorer", "sihost", "ctfmon", "taskhostw", "conhost", "dllhost",
        "RuntimeBroker", "ShellExperienceHost", "ShellHost", "StartMenuExperienceHost", "SearchHost", "SearchApp",
        "SearchUI", "SearchIndexer", "TextInputHost", "LockApp", "ApplicationFrameHost", "SystemSettings",
        "SecurityHealthSystray", "SecurityHealthService", "MsMpEng", "NisSrv", "smartscreen", "SgrmBroker",
        "audiodg", "spoolsv", "WmiPrvSE", "Widgets", "WidgetService", "backgroundTaskHost", "UserOOBEBroker",
        "TrustedInstaller", "TiWorker", "MoUsoCoreWorker", "rundll32",
        // This app.
        "TraysFuneral",
    };

    /// <summary>
    /// Apps the owner chose to keep out of the list. Matched anywhere in the name.
    /// </summary>
    private static readonly string[] HiddenNameParts = ["WhatsApp", "Bluetooth"];

    /// <summary>
    /// Short names that are only hidden on an exact match, so they do not hide unrelated apps.
    /// </summary>
    private static readonly HashSet<string> HiddenExactNames = new(StringComparer.OrdinalIgnoreCase) { "WA" };

    /// <summary>
    /// True for a Windows component, by process or file name, with or without ".exe".
    /// </summary>
    public static bool IsProtectedProcess(string processName)
    {
        var name = processName.Trim();
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            name = name[..^4];
        return ProtectedProcesses.Contains(name);
    }

    /// <summary>
    /// True when <paramref name="path"/> is inside <paramref name="windowsFolder"/> (for example C:\Windows).
    /// </summary>
    public static bool IsInWindowsFolder(string? path, string windowsFolder)
    {
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(windowsFolder))
            return false;

        var folder = Normalize(windowsFolder).TrimEnd('\\') + "\\";
        return Normalize(path).StartsWith(folder, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Whether a running process must be left alone. A process whose path cannot be read is treated as protected.
    /// </summary>
    public static bool IsProtected(string processName, string? exePath, string windowsFolder)
        => IsProtectedProcess(processName)
           || string.IsNullOrWhiteSpace(exePath)
           || IsInWindowsFolder(exePath, windowsFolder);

    /// <summary>
    /// Whether a startup entry must be left alone, judged by the program it starts.
    /// </summary>
    public static bool IsProtectedStartupTarget(string executable, string windowsFolder)
        => IsProtectedProcess(GetFileName(executable)) || IsInWindowsFolder(executable, windowsFolder);

    /// <summary>
    /// Whether an app is hidden from the tray list by the owner's choice.
    /// </summary>
    public static bool ShouldHide(string name)
        => HiddenExactNames.Contains(name.Trim())
           || HiddenNameParts.Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase));

    private static string Normalize(string path)
    {
        var p = path.Trim().Trim('"').Replace('/', '\\');
        return p.StartsWith(@"\\?\", StringComparison.Ordinal) ? p[4..] : p;
    }

    private static string GetFileName(string path)
    {
        var p = Normalize(path);
        var slash = p.LastIndexOf('\\');
        return slash >= 0 ? p[(slash + 1)..] : p;
    }
}
