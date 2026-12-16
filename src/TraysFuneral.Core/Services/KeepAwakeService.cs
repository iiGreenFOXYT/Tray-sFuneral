using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Core.Services;

/// <summary>
/// Keep awake: while on, the PC and its display do not sleep. Not saved; it ends when the app exits, like PowerToys
/// Awake's "keep awake indefinitely".
/// </summary>
public sealed class KeepAwakeService(IKeepAwake keepAwake)
{
    /// <summary>Raised when <see cref="IsOn"/> changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets whether keep awake is on.</summary>
    public bool IsOn { get; private set; }

    /// <summary>Turns keep awake on or off.</summary>
    public void Set(bool on)
    {
        if (on == IsOn)
            return;

        keepAwake.Set(on);
        IsOn = on;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
