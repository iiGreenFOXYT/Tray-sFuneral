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

    /// <summary>Returns the file name of a Windows path without its extension: <c>C:\A\Steam.exe</c> gives <c>Steam</c>.</summary>
    public static string FileNameWithoutExtension(string path)
    {
        var name = path.Trim().Trim('"');
        name = name[(name.LastIndexOfAny(['\\', '/']) + 1)..];
        var dot = name.LastIndexOf('.');
        return dot > 0 ? name[..dot] : name;
    }

    /// <summary>Returns whether two Windows paths name the same file, ignoring case, quotes and slash direction.</summary>
    public static bool SameFile(string? a, string? b)
        => a is not null && b is not null
           && string.Equals(a.Trim().Trim('"').Replace('/', '\\'), b.Trim().Trim('"').Replace('/', '\\'), StringComparison.OrdinalIgnoreCase);
}
