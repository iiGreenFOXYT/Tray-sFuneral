using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Services;

/// <summary>
/// Lists Windows startup entries and enables or disables the signed-in user's ones.
/// Every method does its work off the calling thread.
/// </summary>
public interface IStartupService
{
    /// <summary>Reads every startup entry from the Run keys and the Startup folders.</summary>
    Task<IReadOnlyList<StartupEntry>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Enables or disables <paramref name="entry"/>. Does nothing for entries that cannot change.</summary>
    /// <returns>True when Windows now has the requested state.</returns>
    Task<bool> SetEnabledAsync(StartupEntry entry, bool enabled, CancellationToken cancellationToken = default);
}
