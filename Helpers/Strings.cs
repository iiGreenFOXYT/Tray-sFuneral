using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.Windows.ApplicationModel.Resources;

namespace TraysFuneral.Helpers;

/// <summary>
/// Reads user-facing text from Strings/&lt;language&gt;/Resources.resw.
/// XAML uses x:Uid for the same files; code uses this class.
/// </summary>
public static class Strings
{
    private static readonly ResourceLoader Loader = new();

    public static string Get(string key)
    {
        var value = Loader.GetString(key);
        return string.IsNullOrEmpty(value) ? key : value;
    }

    public static string Format(string key, params object[] args)
        => string.Format(CultureInfo.CurrentCulture, Get(key), args);

    /// <summary>
    /// Read from the same resource file as the text, so the layout always matches the language shown.
    /// </summary>
    public static FlowDirection FlowDirection
        => Get("FlowDirection") == "RightToLeft" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    /// <summary>
    /// A list of names for a confirmation dialog, capped so the dialog stays readable.
    /// </summary>
    public static string NameList(IReadOnlyList<string> names, int max = 8)
    {
        var shown = names.Take(max).Select(n => "\u2022 " + n);
        var text = string.Join(Environment.NewLine, shown);
        return names.Count > max
            ? text + Environment.NewLine + Format("ConfirmMore", names.Count - max)
            : text;
    }
}
