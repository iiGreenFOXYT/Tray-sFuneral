using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using TraysFuneral.Core.Models;
using TraysFuneral.Core.Presentation;
using TraysFuneral.Platform;

namespace TraysFuneral.Converters;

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

/// <summary>Shows a byte count as the localized memory amount ("214 MB"), or nothing when it is unknown.</summary>
public sealed partial class BytesToMemoryTextConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, string language)
        => MemoryFormat.Format(value as long?, ResourceLocalizer.Default);

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}

/// <summary>Shows a tray app's state as the localized line under its name.</summary>
public sealed partial class TrayAppStateToTextConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, string language)
        => ResourceLocalizer.Default.Get(value switch
        {
            TrayAppState.Running => "StatusRunning",
            TrayAppState.NotInTray => "StatusNotInTray",
            TrayAppState.Unidentified => "StatusUnidentified",
            _ => "StatusStopped",
        });

    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}
