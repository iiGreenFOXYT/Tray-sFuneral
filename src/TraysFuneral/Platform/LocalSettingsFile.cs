using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="ISettingsFile"/> at %LOCALAPPDATA%\TraysFuneral\settings.json. In the Store build Windows keeps that
/// folder inside the package's own data, so uninstalling removes it.
/// </summary>
public sealed class LocalSettingsFile : ISettingsFile
{
    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TraysFuneral", "settings.json");

    /// <inheritdoc />
    public string? Read() => File.Exists(_path) ? File.ReadAllText(_path) : null;

    /// <inheritdoc />
    public void Write(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        // Write beside, then replace, so a crash never leaves half a file.
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, text);
        File.Move(temporary, _path, overwrite: true);
    }
}
