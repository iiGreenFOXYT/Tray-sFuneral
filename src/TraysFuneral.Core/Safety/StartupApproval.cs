namespace TraysFuneral.Core.Safety;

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

    /// <summary>Returns whether a StartupApproved value lets the entry start. No value means enabled.</summary>
    public static bool IsEnabled(byte[]? data)
        => data is null || data.Length == 0 || (data[0] & 1) == 0;

    /// <summary>
    /// Returns when a disabled entry was disabled, in UTC, from the time stamp in bytes 4 to 11.
    /// Null for an enabled entry, a value too short to hold a time, or a zero or impossible time.
    /// </summary>
    public static DateTime? DisabledAt(byte[]? data)
    {
        if (IsEnabled(data) || data!.Length < 12)
            return null;

        var fileTime = BitConverter.ToInt64(data, 4);
        if (fileTime <= 0 || fileTime > DateTime.MaxValue.ToFileTimeUtc())
            return null;

        return DateTime.FromFileTimeUtc(fileTime);
    }

    /// <summary>Builds the value that enables or disables an entry, stamped with <paramref name="utcNow"/> when disabling.</summary>
    public static byte[] Encode(bool enabled, DateTime utcNow)
    {
        var data = new byte[12];
        data[0] = enabled ? Enabled : Disabled;
        if (!enabled)
            BitConverter.GetBytes(utcNow.ToFileTimeUtc()).CopyTo(data, 4);
        return data;
    }
}
