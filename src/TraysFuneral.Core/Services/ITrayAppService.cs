using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Services;

/// <summary>
/// Finds the apps that have an icon in the notification area, ends them and starts them again.
/// Every method does its work off the calling thread.
/// </summary>
public interface ITrayAppService
{
    /// <summary>
    /// Lists the apps behind the notification area's icons, one per process,
    /// leaving out Windows components and the apps the owner chose to hide.
    /// </summary>
    Task<IReadOnlyList<TrayApp>> ScanAsync(CancellationToken cancellationToken = default);

    /// <summary>Ends the process behind <paramref name="app"/>.</summary>
    /// <returns>True when that process is no longer running; false when it is protected or would not exit.</returns>
    Task<bool> EndAsync(TrayApp app, CancellationToken cancellationToken = default);

    /// <summary>Starts <paramref name="app"/> again and records its new process ID and start time on it.</summary>
    /// <returns>True when the program started.</returns>
    Task<bool> StartAsync(TrayApp app, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends <paramref name="app"/> and starts it again from the same program. Nothing starts if it could not be ended.
    /// </summary>
    /// <returns>Whether it restarted, could not be ended, or ended and did not start.</returns>
    Task<RestartResult> RestartAsync(TrayApp app, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clicks the app's own icon in the notification area, so the app does what it does when you click it there:
    /// <see cref="TrayClick.Primary"/> usually opens its window, <see cref="TrayClick.Secondary"/> opens its menu.
    /// </summary>
    /// <returns>False when the icon could not be found or this build cannot click icons.</returns>
    Task<bool> ClickIconAsync(TrayApp app, TrayClick click, CancellationToken cancellationToken = default);
}
