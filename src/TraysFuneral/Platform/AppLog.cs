using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace TraysFuneral.Platform;

/// <summary>
/// The app's own log on this PC, in %LOCALAPPDATA%\TraysFuneralData\logs: <c>app.log</c> for events worth knowing
/// (updates, start-up problems), and one <c>crash-*.txt</c> per crash with the error and where it happened. Nothing is
/// ever sent anywhere; the settings page opens the folder so a user can attach a report to a bug report.
/// Writing never throws: a log that cannot be written is skipped.
/// </summary>
internal static class AppLog
{
    /// <summary>app.log is renamed to app.old.log past this size, so the folder never grows past about a megabyte of log.</summary>
    private const long MaxLogBytes = 512 * 1024;

    /// <summary>How many crash reports are kept; older ones are deleted.</summary>
    private const int CrashReportsKept = 10;

    private static readonly Lock Gate = new();

    /// <summary>Gets the log folder.</summary>
    public static string Folder { get; } = Path.Combine(AppData.Folder, "logs");

    /// <summary>Gets the app's version as the user sees it, without the build's commit.</summary>
    public static string Version { get; } = ReadVersion();

    /// <summary>Creates the folder if needed and returns its path.</summary>
    public static string EnsureFolder()
    {
        Directory.CreateDirectory(Folder);
        return Folder;
    }

    /// <summary>Writes one line to app.log.</summary>
    public static void Info(string message) => Write("info", message);

    /// <summary>Writes an error, with the exception's type, message and stack, to app.log.</summary>
    public static void Error(string message, Exception? error = null)
        => Write("error", error is null ? message : $"{message}: {error}");

    /// <summary>Writes a crash report and returns its path, or null when it could not be written.</summary>
    /// <param name="source">Where the error surfaced, for example "UI thread".</param>
    /// <param name="error">The error.</param>
    public static string? WriteCrash(string source, Exception? error)
    {
        try
        {
            lock (Gate)
            {
                EnsureFolder();
                var now = DateTimeOffset.Now;
                var path = Path.Combine(Folder, $"crash-{now:yyyyMMdd-HHmmss-fff}.txt");
                var report = new StringBuilder()
                    .AppendLine("Tray's Funeral crash report")
                    .AppendLine("Attach this file to a bug report: https://github.com/iiGreenFOXYT/Tray-sFuneral/issues")
                    .AppendLine("or send it to karemyossry147@gmail.com. It stays on this PC unless you send it.")
                    .AppendLine()
                    .AppendLine(CultureInfo.InvariantCulture, $"Time: {now:O}")
                    .AppendLine(CultureInfo.InvariantCulture, $"Version: {Version}")
                    .AppendLine(CultureInfo.InvariantCulture, $"Windows: {Environment.OSVersion.Version} {RuntimeInformation.OSArchitecture}")
                    .AppendLine(CultureInfo.InvariantCulture, $"Process: {RuntimeInformation.ProcessArchitecture}, .NET {Environment.Version}")
                    .AppendLine(CultureInfo.InvariantCulture, $"Where: {source}")
                    .AppendLine()
                    .AppendLine(error?.ToString() ?? "(no exception object)")
                    .ToString();
                File.WriteAllText(path, report);
                DeleteOldCrashReports();
                Write("error", $"Crash ({source}), report {Path.GetFileName(path)}: {error?.GetType().Name}: {error?.Message}");
                return path;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Could not write a crash report: {ex.Message}");
            return null;
        }
    }

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                EnsureFolder();
                var path = Path.Combine(Folder, "app.log");
                var file = new FileInfo(path);
                if (file.Exists && file.Length > MaxLogBytes)
                    File.Move(path, Path.Combine(Folder, "app.old.log"), overwrite: true);

                File.AppendAllText(path, string.Create(
                    CultureInfo.InvariantCulture,
                    $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} {level} [{Version}] {message}{Environment.NewLine}"));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Could not write the log: {ex.Message}");
        }
    }

    private static void DeleteOldCrashReports()
    {
        foreach (var old in new DirectoryInfo(Folder).GetFiles("crash-*.txt").OrderByDescending(f => f.Name).Skip(CrashReportsKept))
            old.Delete();
    }

    private static string ReadVersion()
    {
        var version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                      ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
                      ?? "unknown";

        // The SDK adds "+<commit>"; the user knows the version without it.
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        return plus > 0 ? version[..plus] : version;
    }
}
