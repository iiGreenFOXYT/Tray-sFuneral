using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TraysFuneral.Core.Abstractions;
using TraysFuneral.Core.ViewModels;

namespace TraysFuneral.Platform;

/// <summary>
/// <see cref="IDialogService"/> that shows a <see cref="ContentDialog"/> inside the flyout window.
/// </summary>
public sealed class ContentDialogService(ILocalizer text) : IDialogService
{
    private FrameworkElement? _host;

    /// <inheritdoc />
    public bool IsOpen { get; private set; }

    /// <summary>Sets the element whose window shows the dialogs. Call once the view exists.</summary>
    public void Attach(FrameworkElement host) => _host = host;

    /// <inheritdoc />
    public async Task<bool> ConfirmAsync(ConfirmRequest request)
    {
        var host = _host;
        if (IsOpen || host is null || host.XamlRoot is null)
            return false;

        IsOpen = true;
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = host.XamlRoot,
                Style = Application.Current.Resources["DefaultContentDialogStyle"] as Style,
                FlowDirection = host.FlowDirection,
                Title = request.Title,
                Content = new ScrollViewer
                {
                    Content = new TextBlock { Text = request.Message, TextWrapping = TextWrapping.Wrap },
                },
                PrimaryButtonText = request.PrimaryButton,
                CloseButtonText = text.Get("DialogCancel"),
                // Enter cancels; ending apps or disabling startup needs a deliberate click.
                DefaultButton = ContentDialogButton.Close,
            };

            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
        finally
        {
            IsOpen = false;
        }
    }
}
