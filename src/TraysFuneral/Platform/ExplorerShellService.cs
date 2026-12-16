using System.ComponentModel;
using System.Diagnostics;
using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="IShellService"/> that starts File Explorer with <c>/select,</c>, the way Task Manager's
/// Open file location does.
/// </summary>
public sealed class ExplorerShellService : IShellService
{
    /// <inheritdoc />
    public bool ShowInFolder(string filePath)
    {
        if (!File.Exists(filePath))
            return false;

        try
        {
            var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            // Explorer reads its own command line: the path goes in quotes after the comma. A Windows path cannot hold a quote.
            using var process = Process.Start(new ProcessStartInfo(explorer, $"/select,\"{filePath}\"") { UseShellExecute = false });
            return process is not null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            Debug.WriteLine($"Could not open the folder of {filePath}: {ex.Message}");
            return false;
        }
    }
}
