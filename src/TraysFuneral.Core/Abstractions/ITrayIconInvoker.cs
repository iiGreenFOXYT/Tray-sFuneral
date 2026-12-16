using TraysFuneral.Core.Models;

namespace TraysFuneral.Core.Abstractions;

/// <summary>
/// Clicks an app's own icon in the notification area, as the user would, so the app opens its window or its menu.
/// Uses UI Automation and ordinary mouse input only; nothing is injected into Explorer.
/// </summary>
public interface ITrayIconInvoker
{
    /// <summary>
    /// Clicks the icon identified by <paramref name="icon"/>, or failing that the icon named <paramref name="name"/>,
    /// opening the hidden icons flyout first when the icon is in it.
    /// </summary>
    /// <returns>False when the icon could not be found.</returns>
    Task<bool> ClickAsync(TrayIconRef? icon, string? name, TrayClick click, CancellationToken cancellationToken);
}
