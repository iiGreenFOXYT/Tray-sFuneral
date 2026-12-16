using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.Windows.ApplicationModel.Resources;
using TraysFuneral.Core.Abstractions;

namespace TraysFuneral.Platform;

/// <summary>
/// Reads user-facing text from Strings/&lt;language&gt;/Resources.resw.
/// XAML uses x:Uid for the same files; code uses this class.
/// </summary>
public sealed class ResourceLocalizer : ILocalizer
{
    private readonly ResourceLoader _loader = new();

    /// <summary>Gets the instance the whole app shares.</summary>
    public static ResourceLocalizer Default { get; } = new();

    /// <summary>
    /// Gets the layout direction, read from the same resource file as the text
    /// so the layout always matches the language shown.
    /// </summary>
    public FlowDirection FlowDirection
        => Get("FlowDirection") == "RightToLeft" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    /// <inheritdoc />
    public string Get(string key)
    {
        var value = _loader.GetString(key);
        return string.IsNullOrEmpty(value) ? key : value;
    }

    /// <inheritdoc />
    public string Format(string key, params object[] args)
        => string.Format(CultureInfo.CurrentCulture, Get(key), args);
}
