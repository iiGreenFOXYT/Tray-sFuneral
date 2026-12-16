namespace TraysFuneral.Core.Safety;

/// <summary>
/// Reads the program path out of a startup command line such as
/// <c>"C:\Program Files\App\app.exe" --tray</c>.
/// </summary>
public static class StartupCommand
{
    /// <summary>Returns the program path at the start of <paramref name="command"/>, without quotes or arguments.</summary>
    public static string GetExecutable(string command)
    {
        var c = command.Trim();

        if (c.StartsWith('"'))
        {
            var end = c.IndexOf('"', 1);
            return end > 1 ? c[1..end] : c.Trim('"');
        }

        var exe = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exe >= 0)
            return c[..(exe + 4)];

        var space = c.IndexOf(' ');
        return space > 0 ? c[..space] : c;
    }
}
