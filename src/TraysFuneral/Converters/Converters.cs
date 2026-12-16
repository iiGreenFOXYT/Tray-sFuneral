using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using TraysFuneral.Platform;

namespace TraysFuneral.Converters;

/// <summary>Shows a running flag as the localized "Running" or "Stopped".</summary>
public sealed partial class BoolToStatusTextConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, string language)
        => ResourceLocalizer.Default.Get(value is true ? "StatusRunning" : "StatusStopped");

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}

/// <summary>Shows an enabled flag as the localized "Enabled" or "Disabled".</summary>
public sealed partial class BoolToEnabledTextConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, string language)
        => ResourceLocalizer.Default.Get(value is true ? "StatusEnabled" : "StatusDisabled");

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}

/// <summary>
/// Visible for true and collapsed for false; with ConverterParameter="Invert", the other way round.
/// For {Binding} in data templates, where x:Bind's own bool to Visibility conversion is not available.
/// </summary>
public sealed partial class BoolToVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, string language)
        => (value is true) != (parameter is "Invert") ? Visibility.Visible : Visibility.Collapsed;

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}
