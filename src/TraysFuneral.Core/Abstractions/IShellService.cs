namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// What the app asks File Explorer to do. Implementations block, so callers run them off the UI thread.
/// </summary>
public interface IShellService
{
    /// <summary>Opens the folder that holds <paramref name="filePath"/> in File Explorer, with the file selected.</summary>
    /// <returns>False when the file does not exist or File Explorer could not be started.</returns>
    bool ShowInFolder(string filePath);
}
