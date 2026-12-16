using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// Reads the icons currently shown in the notification area.
/// </summary>
public interface ITrayIconSource
{
    /// <summary>Returns every icon found, including hidden (overflow) icons.</summary>
    Task<IReadOnlyList<TrayIcon>> ScanAsync(CancellationToken cancellationToken);
}
