namespace TraysFuneral.Core.Abstractions;

/// <summary>The file the app's settings live in. Implementations block and may throw <see cref="IOException"/>.</summary>
public interface ISettingsFile
{
    /// <summary>Returns the file's text, or null when there is no file yet.</summary>
    string? Read();

    /// <summary>Replaces the file's text.</summary>
    void Write(string text);
}
