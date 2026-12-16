using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// Whether Tray's Funeral itself starts at sign-in: a startup task in the Store build, this user's Run value
/// "TraysFuneral" in the zip build. Off unless the user turns it on.
/// </summary>
public interface ISelfStartup
{
    /// <summary>Reads the current state.</summary>
    Task<SelfStartupState> GetStateAsync();

    /// <summary>Turns starting at sign-in on or off and returns the state Windows now reports.</summary>
    Task<SelfStartupState> SetAsync(bool enabled);
}
