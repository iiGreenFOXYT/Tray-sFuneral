using Microsoft.UI.Xaml;

namespace TraysFuneral.Screenshots;

/// <summary>
/// Parsed from <c>TraysFuneral.exe --screenshot &lt;language&gt; &lt;Light|Dark&gt; &lt;folder&gt;</c>.
/// Used by CI and for Store screenshots; see docs/SCREENSHOTS.md.
/// </summary>
/// <param name="Language">A language the app ships, for example en-US or ar.</param>
/// <param name="Theme">The theme to draw in.</param>
/// <param name="Folder">Where the PNG files go.</param>
internal sealed record ScreenshotRequest(string Language, ApplicationTheme Theme, string Folder)
{
    private const string Switch = "--screenshot";

    /// <summary>Gets the file name stem, for example <c>ar-dark</c>.</summary>
    public string Suffix => $"{Language}-{Theme}".ToLowerInvariant();

    /// <summary>Writes <paramref name="error"/> to <c>error-&lt;suffix&gt;.txt</c> in the output folder, for CI to show.</summary>
    public void WriteError(Exception error)
    {
        Directory.CreateDirectory(Folder);
        File.AppendAllText(Path.Combine(Folder, $"error-{Suffix}.txt"), error + Environment.NewLine);
    }

    /// <summary>Reads the request from the command line, or returns null for a normal start.</summary>
    public static ScreenshotRequest? Parse(IReadOnlyList<string> args)
    {
        var at = args.ToList().IndexOf(Switch);
        if (at < 0 || at + 3 >= args.Count)
            return null;

        var theme = string.Equals(args[at + 2], "Dark", StringComparison.OrdinalIgnoreCase)
            ? ApplicationTheme.Dark
            : ApplicationTheme.Light;
        return new ScreenshotRequest(args[at + 1], theme, args[at + 3]);
    }
}
