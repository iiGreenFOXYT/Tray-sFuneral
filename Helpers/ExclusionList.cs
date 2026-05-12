namespace TraysFuneral.Helpers;

/// <summary>
/// Maintains a list of system applications that should be excluded from tray management.
/// </summary>
public static class ExclusionList
{
    /// <summary>
    /// Tray application names that should not be managed.
    /// </summary>
    private static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase)
    {
        "WhatsApp",
        "Bluetooth",
        "WA",
        "BluetoothSettings"
    };

    /// <summary>
    /// Determines if an application should be excluded from management.
    /// </summary>
    /// <param name="name">The application name to check</param>
    /// <returns>True if the application should be excluded, false otherwise</returns>
    public static bool ShouldExclude(string name)
        => Excluded.Contains(name) ||
           Excluded.Any(e => name.Contains(e, StringComparison.OrdinalIgnoreCase));
}
