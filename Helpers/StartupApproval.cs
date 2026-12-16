namespace TraysFuneral.Helpers;

/// <summary>
/// The values Task Manager and Settings store under
/// HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved.
/// The first byte is even when the entry may start and odd when it is disabled;
/// a disabled value also carries the time it was disabled.
/// Using the same values means Windows, Task Manager and this app always agree.
/// </summary>
public static class StartupApproval
{
    private const byte Enabled = 0x02;
    private const byte Disabled = 0x03;

    public static bool IsEnabled(byte[]? data)
        => data is null || data.Length == 0 || (data[0] & 1) == 0;

    public static byte[] Encode(bool enabled, DateTime utcNow)
    {
        var data = new byte[12];
        data[0] = enabled ? Enabled : Disabled;
        if (!enabled)
            BitConverter.GetBytes(utcNow.ToFileTimeUtc()).CopyTo(data, 4);
        return data;
    }
}
