// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// A thin bar that is filled up to a value from 0 to 100. Asks for no width of its own, so that it never makes its card wider.
/// </summary>
public sealed class FillBar : Control
{
    /// <summary>Defines the <see cref="Value"/> property.</summary>
    public static readonly StyledProperty<double> ValueProperty = AvaloniaProperty.Register<FillBar, double>(nameof(Value));

    /// <summary>Defines the <see cref="Fill"/> property.</summary>
    public static readonly StyledProperty<IBrush> FillProperty = AvaloniaProperty.Register<FillBar, IBrush>(nameof(Fill));

    /// <summary>Defines the <see cref="Track"/> property.</summary>
    public static readonly StyledProperty<IBrush> TrackProperty = AvaloniaProperty.Register<FillBar, IBrush>(nameof(Track));

    /// <summary>Defines the <see cref="CornerRadius"/> property.</summary>
    public static readonly StyledProperty<double> CornerRadiusProperty = AvaloniaProperty.Register<FillBar, double>(nameof(CornerRadius));

    static FillBar()
    {
        AffectsRender<FillBar>(ValueProperty, FillProperty, TrackProperty, CornerRadiusProperty);
    }

    /// <summary>Gets or sets the filled share in percent.</summary>
    public double Value
    {
        get { return GetValue(ValueProperty); }
        set { SetValue(ValueProperty, value); }
    }

    /// <summary>Gets or sets the brush of the filled part.</summary>
    public IBrush Fill
    {
        get { return GetValue(FillProperty); }
        set { SetValue(FillProperty, value); }
    }

    /// <summary>Gets or sets the brush of the whole bar.</summary>
    public IBrush Track
    {
        get { return GetValue(TrackProperty); }
        set { SetValue(TrackProperty, value); }
    }

    /// <summary>Gets or sets the radius of the corners.</summary>
    public double CornerRadius
    {
        get { return GetValue(CornerRadiusProperty); }
        set { SetValue(CornerRadiusProperty, value); }
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        using DrawingContext.PushedState clip = context.PushClip(new RoundedRect(new Rect(Bounds.Size), CornerRadius));

        context.FillRectangle(Track, new Rect(Bounds.Size));
        context.FillRectangle(Fill, new Rect(0, 0, Bounds.Width * Math.Clamp(Value, 0, 100) / 100, Bounds.Height), (float)CornerRadius);
    }
}
