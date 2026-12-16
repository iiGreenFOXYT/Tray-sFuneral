using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using TraysFuneral.Platform;

namespace TraysFuneral.Converters;

/// <summary>True shows the element; false collapses it.</summary>
public sealed partial class BoolToVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is true ? Visibility.Visible : Visibility.Collapsed;

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => value is Visibility.Visible;
}

/// <summary>False shows the element; true collapses it.</summary>
public sealed partial class InverseBoolToVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is false ? Visibility.Visible : Visibility.Collapsed;

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => value is not Visibility.Visible;
}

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

/// <summary>Green for true, gray for false; used for both the running and the enabled badges.</summary>
public sealed partial class BoolToStatusBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush On = new(Colors.Green);
    private static readonly SolidColorBrush Off = new(Colors.Gray);

    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is true ? On : Off;

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}
