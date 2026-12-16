namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// Looks up user-facing text by resource key, in the language Windows chose for the app.
/// </summary>
public interface ILocalizer
{
    /// <summary>Returns the text for <paramref name="key"/>, or the key itself when it is missing.</summary>
    string Get(string key);

    /// <summary>Returns the text for <paramref name="key"/> with its <c>{0}</c> style placeholders filled in.</summary>
    string Format(string key, params object[] args);
}
