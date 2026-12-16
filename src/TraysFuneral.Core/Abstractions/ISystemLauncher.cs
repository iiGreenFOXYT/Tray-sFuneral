using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Abstractions;

/// <summary>Opens tools that come with Windows. Implementations block, so callers run them off the UI thread.</summary>
public interface ISystemLauncher
{
    /// <summary>Opens <paramref name="tool"/>.</summary>
    /// <returns>False when Windows could not open it.</returns>
    bool Launch(SystemTool tool);
}
