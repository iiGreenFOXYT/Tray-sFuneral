using System.Globalization;
using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Core.Presentation;

/// <summary>
/// Writes a memory amount the way Task Manager does: whole megabytes below one gigabyte, then gigabytes with one decimal.
/// </summary>
public static class MemoryFormat
{
    private const double Megabyte = 1024 * 1024;
    private const double Gigabyte = Megabyte * 1024;

    /// <summary>Returns the localized amount, or an empty string when <paramref name="bytes"/> is unknown.</summary>
    public static string Format(long? bytes, ILocalizer text)
    {
        if (bytes is not { } value || value < 0)
            return "";

        if (value >= Gigabyte)
            return text.Format("MemoryGigabytes", (value / Gigabyte).ToString("0.0", CultureInfo.CurrentCulture));

        // Anything that runs uses at least some memory, so never show zero.
        var megabytes = Math.Max(1, (long)Math.Round(value / Megabyte, MidpointRounding.AwayFromZero));
        return text.Format("MemoryMegabytes", megabytes.ToString("N0", CultureInfo.CurrentCulture));
    }
}
