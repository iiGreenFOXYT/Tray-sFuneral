using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace TraysFuneral.Icons;

/// <summary>
/// Draws one Saqr Icons outline icon in the inherited foreground colour, with the set's stroke: 1.75 on a 24 by 24
/// grid, square caps, mitred joins. Set <see cref="Icon"/> to a name from <see cref="SaqrIcons.PathData"/> and the
/// size with Width and Height.
/// </summary>
public sealed partial class SaqrIcon : UserControl
{
    /// <summary>Identifies the <see cref="Icon"/> property.</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(string), typeof(SaqrIcon), new PropertyMetadata(null, (d, _) => ((SaqrIcon)d).Update()));

    /// <summary>Identifies the <see cref="MirroredWhenRightToLeft"/> property.</summary>
    public static readonly DependencyProperty MirroredWhenRightToLeftProperty = DependencyProperty.Register(
        nameof(MirroredWhenRightToLeft), typeof(bool), typeof(SaqrIcon), new PropertyMetadata(false, (d, _) => ((SaqrIcon)d).Update()));

    private readonly Path _path = new()
    {
        StrokeThickness = 1.75,
        StrokeStartLineCap = PenLineCap.Square,
        StrokeEndLineCap = PenLineCap.Square,
        StrokeLineJoin = PenLineJoin.Miter,
        StrokeMiterLimit = 4,
    };

    private readonly Canvas _canvas = new() { Width = 24, Height = 24, FlowDirection = FlowDirection.LeftToRight };

    /// <summary>Creates the icon. It is decorative: the button around it carries the accessible name.</summary>
    public SaqrIcon()
    {
        Width = Height = 16;
        IsTabStop = false;
        AutomationProperties.SetAccessibilityView(this, AccessibilityView.Raw);
        _path.SetBinding(Shape.StrokeProperty, new Binding { Source = this, Path = new PropertyPath(nameof(Foreground)) });
        _canvas.Children.Add(_path);
        Content = new Viewbox { Child = _canvas };
    }

    /// <summary>Gets or sets the Saqr Icons name, for example <c>refresh-cw</c>.</summary>
    public string? Icon
    {
        get => (string?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Gets or sets whether the icon flips in right-to-left layouts. Only for icons that point a way, such as arrows.</summary>
    public bool MirroredWhenRightToLeft
    {
        get => (bool)GetValue(MirroredWhenRightToLeftProperty);
        set => SetValue(MirroredWhenRightToLeftProperty, value);
    }

    private void Update()
    {
        // A right-to-left parent mirrors what it draws. Only icons that point a way follow it.
        if (MirroredWhenRightToLeft)
            _canvas.ClearValue(FlowDirectionProperty);
        else
            _canvas.FlowDirection = FlowDirection.LeftToRight;

        _path.Data = Icon is not null && SaqrIcons.PathData.TryGetValue(Icon, out var data)
            ? (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), data)
            : null;
    }
}
