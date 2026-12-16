using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Core.ViewModels;

/// <summary>
/// A question shown before a bulk action. Nothing happens unless the user chooses <see cref="PrimaryButton"/>.
/// </summary>
/// <param name="Title">The dialog title.</param>
/// <param name="Message">The question, followed by the names of the items it touches.</param>
/// <param name="PrimaryButton">The text of the button that goes ahead.</param>
public sealed record ConfirmRequest(string Title, string Message, string PrimaryButton)
{
    /// <summary>How many names the dialog lists before it summarizes the rest.</summary>
    public const int MaxNamesShown = 8;

    /// <summary>
    /// Builds a request from resource keys and the names of the items the action will touch.
    /// </summary>
    public static ConfirmRequest For(ILocalizer text, string titleKey, string messageKey, string buttonKey, IReadOnlyList<string> names)
        => new(
            text.Get(titleKey),
            text.Get(messageKey) + Environment.NewLine + Environment.NewLine + NameList(text, names),
            text.Get(buttonKey));

    /// <summary>
    /// A bulleted list of names, capped at <see cref="MaxNamesShown"/> so the dialog stays readable.
    /// </summary>
    internal static string NameList(ILocalizer text, IReadOnlyList<string> names)
    {
        var shown = string.Join(Environment.NewLine, names.Take(MaxNamesShown).Select(name => "\u2022 " + name));
        return names.Count > MaxNamesShown
            ? shown + Environment.NewLine + text.Format("ConfirmMore", names.Count - MaxNamesShown)
            : shown;
    }
}
