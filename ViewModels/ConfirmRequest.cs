using TraysFuneral.Helpers;

namespace TraysFuneral.ViewModels;

/// <summary>
/// A question the view shows before a bulk action. The view answers true only when the user agrees.
/// </summary>
public sealed record ConfirmRequest(string Title, string Message, string PrimaryButton)
{
    /// <summary>
    /// Builds a request from resource keys and the names of the items the action will touch.
    /// </summary>
    public static ConfirmRequest For(string titleKey, string messageKey, string buttonKey, IReadOnlyList<string> names)
        => new(
            Strings.Get(titleKey),
            Strings.Get(messageKey) + Environment.NewLine + Environment.NewLine + Strings.NameList(names),
            Strings.Get(buttonKey));
}
