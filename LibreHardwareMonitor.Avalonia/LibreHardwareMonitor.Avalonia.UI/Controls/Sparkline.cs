// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Draws a small line with a light area below it.
/// </summary>
public sealed class Sparkline : Control
{
    /// <summary>Defines the <see cref="Values"/> property.</summary>
    public static readonly StyledProperty<IReadOnlyList<float>> ValuesProperty = AvaloniaProperty.Register<Sparkline, IReadOnlyList<float>>(nameof(Values));

    /// <summary>Defines the <see cref="Stroke"/> property.</summary>
    public static readonly StyledProperty<IBrush> StrokeProperty = AvaloniaProperty.Register<Sparkline, IBrush>(nameof(Stroke));

    /// <summary>
    /// The smallest range that fills the height. Keeps tiny changes from looking dramatic.
    /// </summary>
    private const double MinimumSpan = 20;

    static Sparkline()
    {
        AffectsRender<Sparkline>(ValuesProperty, StrokeProperty);
    }

    /// <summary>Gets or sets the values, oldest first.</summary>
    public IReadOnlyList<float> Values
    {
        get { return GetValue(ValuesProperty); }
        set { SetValue(ValuesProperty, value); }
    }

    /// <summary>Gets or sets the brush of the line.</summary>
    public IBrush Stroke
    {
        get { return GetValue(StrokeProperty); }
        set { SetValue(StrokeProperty, value); }
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        IReadOnlyList<float> values = Values;
        Size size = Bounds.Size;

        if (values == null || values.Count < 2 || size.Width <= 0 || size.Height <= 0)
            return;

        double low = values.Min();
        double high = values.Max();
        double span = Math.Max(high - low, MinimumSpan);
        double bottom = (low + high) / 2 - span / 2;

        // Skip points that would share a pixel.
        int step = Math.Max(1, (int)(values.Count / size.Width));
        List<Point> points = new();

        for (int index = 0; index < values.Count; index += step)
        {
            points.Add(new Point(index * size.Width / (values.Count - 1),
                size.Height * (0.88 - (values[index] - bottom) / span * 0.76)));
        }

        context.DrawGeometry(Stroke, null, Build(points, size), 0.14);
        context.DrawGeometry(null, new Pen(Stroke, 2, lineJoin: PenLineJoin.Round), Build(points, null));
    }

    /// <summary>
    /// Creates the line, or the area below it when a size is given.
    /// </summary>
    private static StreamGeometry Build(List<Point> points, Size? area)
    {
        StreamGeometry geometry = new();
        using StreamGeometryContext path = geometry.Open();

        path.BeginFigure(area is { } size ? new Point(points[0].X, size.Height) : points[0], area != null);

        foreach (Point point in points)
            path.LineTo(point);

        if (area is { } bounds)
            path.LineTo(new Point(points[^1].X, bounds.Height));

        path.EndFigure(area != null);

        return geometry;
    }
}

/// <summary>
/// Adds a drawing helper with an opacity.
/// </summary>
internal static class DrawingContextExtensions
{
    /// <summary>
    /// Draws a geometry with the given opacity.
    /// </summary>
    public static void DrawGeometry(this DrawingContext context, IBrush brush, IPen pen, Geometry geometry, double opacity)
    {
        using (context.PushOpacity(opacity))
            context.DrawGeometry(brush, pen, geometry);
    }
}
