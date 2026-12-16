namespace TraysFuneral.Core.Models;

/// <summary>
/// Facts about the running app that the safety rules need.
/// </summary>
/// <param name="CurrentProcessId">This app's process ID.</param>
/// <param name="CurrentSessionId">The signed-in user's Windows session.</param>
/// <param name="WindowsFolder">The Windows folder, for example C:\Windows.</param>
public sealed record SystemContext(int CurrentProcessId, int CurrentSessionId, string WindowsFolder);
