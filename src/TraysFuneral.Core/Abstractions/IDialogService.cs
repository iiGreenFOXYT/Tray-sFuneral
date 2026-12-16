using TraysFuneral.Core.ViewModels;

namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// Shows confirmation dialogs on behalf of the view models.
/// </summary>
public interface IDialogService
{
    /// <summary>Gets whether a dialog is showing. Keyboard shortcuts stay idle while it is.</summary>
    bool IsOpen { get; }

    /// <summary>Shows <paramref name="request"/> and returns true only when the user chooses its primary button.</summary>
    Task<bool> ConfirmAsync(ConfirmRequest request);
}
