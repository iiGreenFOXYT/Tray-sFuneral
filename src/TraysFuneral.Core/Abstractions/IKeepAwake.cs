namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// Keeps the PC from sleeping (SetThreadExecutionState), without changing the power plan. Ends when the app exits.
/// </summary>
public interface IKeepAwake
{
    /// <summary>Starts or stops keeping the PC and its display awake.</summary>
    void Set(bool on);
}
