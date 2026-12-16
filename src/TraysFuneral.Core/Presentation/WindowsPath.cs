namespace TraysFuneral.Core.Presentation;

/// <summary>
/// Windows path checks written as string rules, because <see cref="System.IO.Path"/> follows the rules of the OS the
/// tests run on.
/// </summary>
public static class WindowsPath
{
    /// <summary>Returns whether <paramref name="path"/> is a full path: a drive letter and a backslash, or a UNC path.</summary>
    public static bool IsFullPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        var p = path.Trim();
        return (p.Length >= 3 && char.IsAsciiLetter(p[0]) && p[1] == ':' && p[2] is '\\' or '/')
               || p.StartsWith(@"\\", StringComparison.Ordinal);
    }
}
