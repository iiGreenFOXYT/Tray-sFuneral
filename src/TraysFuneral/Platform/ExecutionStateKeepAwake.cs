using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="IKeepAwake"/> on SetThreadExecutionState, as PowerToys Awake does. The request belongs to the calling
/// thread, so it is always made from the UI thread, which lives as long as the app; Windows drops it when the app exits.
/// The power plan is not changed.
/// </summary>
public sealed class ExecutionStateKeepAwake : IKeepAwake
{
    private const uint Continuous = 0x80000000;
    private const uint SystemRequired = 0x00000001;
    private const uint DisplayRequired = 0x00000002;

    /// <inheritdoc />
    public void Set(bool on)
        => NativeMethods.SetThreadExecutionState(on ? Continuous | SystemRequired | DisplayRequired : Continuous);
}
