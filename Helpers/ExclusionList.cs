namespace TraysFuneral.Helpers;

public static class ExclusionList
{
    private static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase)
    {
        "WhatsApp",
        "Bluetooth",
        "WA",
        "BluetoothSettings"
    };

    public static bool ShouldExclude(string name)
    {
        return Excluded.Contains(name) ||
               Excluded.Any(e => name.Contains(e, StringComparison.OrdinalIgnoreCase));
    }
}
