// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Draws coloured parts side by side. The hatched end of a part marks memory that is held without use.
/// </summary>
public sealed class StackedBar : Control
{
    /// <summary>Defines the <see cref="Segments"/> property.</summary>
    public static readonly StyledProperty<IReadOnlyList<StackedBarSegment>> SegmentsProperty =
        AvaloniaProperty.Register<StackedBar, IReadOnlyList<StackedBarSegment>>(nameof(Segments));

    /// <summary>Defines the <see cref="Track"/> property.</summary>
    public static readonly StyledProperty<IBrush> TrackProperty = AvaloniaProperty.Register<StackedBar, IBrush>(nameof(Track));

    /// <summary>Defines the <see cref="CornerRadius"/> property.</summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty = AvaloniaProperty.Register<StackedBar, CornerRadius>(nameof(CornerRadius));

    private const double Gap = 2;
    private const double HatchPitch = 8;

    static StackedBar()
    {
        AffectsRender<StackedBar>(SegmentsProperty, TrackProperty, CornerRadiusProperty);
    }

    /// <summary>Gets or sets the parts from left to right.</summary>
    public IReadOnlyList<StackedBarSegment> Segments
    {
        get { return GetValue(SegmentsProperty); }
        set { SetValue(SegmentsProperty, value); }
    }

    /// <summary>Gets or sets the brush of the empty part.</summary>
    public IBrush Track
    {
        get { return GetValue(TrackProperty); }
        set { SetValue(TrackProperty, value); }
    }

    /// <summary>Gets or sets the corners of the whole bar.</summary>
    public CornerRadius CornerRadius
    {
        get { return GetValue(CornerRadiusProperty); }
        set { SetValue(CornerRadiusProperty, value); }
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        Rect bounds = new(Bounds.Size);

        using DrawingContext.PushedState clip = context.PushClip(new RoundedRect(bounds, CornerRadius));
        context.FillRectangle(Track, bounds);

        if (Segments == null)
            return;

        double x = 0;

        foreach (StackedBarSegment segment in Segments)
        {
            double width = segment.Fraction * bounds.Width;
            double hatched = segment.HatchedFraction * bounds.Width;
            Color color = Color.Parse(segment.Color);

            if (width > Gap)
            {
                context.FillRectangle(new SolidColorBrush(color), new Rect(x, 0, width - Gap, bounds.Height));

                if (hatched > Gap)
                    DrawHatch(context, new Rect(x + width - hatched, 0, hatched - Gap, bounds.Height));
            }

            x += width;
        }
    }

    /// <summary>
    /// Darkens an area with diagonal stripes.
    /// </summary>
    private static void DrawHatch(DrawingContext context, Rect area)
    {
        using DrawingContext.PushedState clip = context.PushClip(area);
        Pen pen = new(new SolidColorBrush(Colors.Black, 0.6), 3.5);

        for (double x = area.Left - area.Height; x < area.Right + HatchPitch; x += HatchPitch)
            context.DrawLine(pen, new Point(x, area.Height + 1), new Point(x + area.Height + 2, -1));
    }
}
