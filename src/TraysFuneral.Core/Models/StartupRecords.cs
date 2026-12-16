namespace TraysFuneral.Core.Models;

/// <summary>Whose startup entries: the signed-in user's, or every user's.</summary>
public enum StartupScope
{
    /// <summary>HKEY_CURRENT_USER and the user's Startup folder.</summary>
    CurrentUser,

    /// <summary>HKEY_LOCAL_MACHINE and the all-users Startup folder.</summary>
    AllUsers,
}

/// <summary>Which StartupApproved list a value belongs to.</summary>
public enum ApprovalList
{
    /// <summary>Approvals for Run registry values.</summary>
    Run,

    /// <summary>Approvals for Startup folder shortcuts, keyed by file name.</summary>
    StartupFolder,
}

/// <summary>A registry value that starts a program.</summary>
/// <param name="Name">The value name.</param>
/// <param name="Command">The command line.</param>
public sealed record StartupValue(string Name, string Command);

/// <summary>A shortcut in a Startup folder.</summary>
/// <param name="FileName">The file name with its extension, as StartupApproved stores it.</param>
/// <param name="FullPath">The full path to the shortcut.</param>
public sealed record StartupShortcut(string FileName, string FullPath);
