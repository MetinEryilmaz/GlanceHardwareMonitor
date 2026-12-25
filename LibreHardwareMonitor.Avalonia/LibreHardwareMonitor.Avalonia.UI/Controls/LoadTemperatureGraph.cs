// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Draws the load as bars and the temperature as a line above them. Both use a scale from 0 to 100.
/// </summary>
public sealed class LoadTemperatureGraph : Control
{
    /// <summary>Defines the <see cref="Samples"/> property.</summary>
    public static readonly StyledProperty<IReadOnlyList<GraphSample>> SamplesProperty =
        AvaloniaProperty.Register<LoadTemperatureGraph, IReadOnlyList<GraphSample>>(nameof(Samples));

    /// <summary>Defines the <see cref="LoadBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush> LoadBrushProperty = AvaloniaProperty.Register<LoadTemperatureGraph, IBrush>(nameof(LoadBrush));

    /// <summary>Defines the <see cref="TemperatureBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush> TemperatureBrushProperty = AvaloniaProperty.Register<LoadTemperatureGraph, IBrush>(nameof(TemperatureBrush));

    /// <summary>Defines the <see cref="EdgeBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush> EdgeBrushProperty = AvaloniaProperty.Register<LoadTemperatureGraph, IBrush>(nameof(EdgeBrush));

    /// <summary>Defines the <see cref="LineWidth"/> property.</summary>
    public static readonly StyledProperty<double> LineWidthProperty = AvaloniaProperty.Register<LoadTemperatureGraph, double>(nameof(LineWidth), 3);

    /// <summary>Defines the <see cref="MaximumBars"/> property.</summary>
    public static readonly StyledProperty<int> MaximumBarsProperty = AvaloniaProperty.Register<LoadTemperatureGraph, int>(nameof(MaximumBars));

    private const double BarShare = 0.65;

    /// <summary>
    /// The width that the dark edge adds on each side of the line.
    /// </summary>
    private const double EdgeWidth = 2;

    static LoadTemperatureGraph()
    {
        AffectsRender<LoadTemperatureGraph>(SamplesProperty, LoadBrushProperty, TemperatureBrushProperty, EdgeBrushProperty, LineWidthProperty, MaximumBarsProperty);
    }

    /// <summary>Gets or sets the points, oldest first.</summary>
    public IReadOnlyList<GraphSample> Samples
    {
        get { return GetValue(SamplesProperty); }
        set { SetValue(SamplesProperty, value); }
    }

    /// <summary>Gets or sets the brush of the load bars.</summary>
    public IBrush LoadBrush
    {
        get { return GetValue(LoadBrushProperty); }
        set { SetValue(LoadBrushProperty, value); }
    }

    /// <summary>Gets or sets the brush of the temperature line.</summary>
    public IBrush TemperatureBrush
    {
        get { return GetValue(TemperatureBrushProperty); }
        set { SetValue(TemperatureBrushProperty, value); }
    }

    /// <summary>Gets or sets the brush that separates the line from the bars.</summary>
    public IBrush EdgeBrush
    {
        get { return GetValue(EdgeBrushProperty); }
        set { SetValue(EdgeBrushProperty, value); }
    }

    /// <summary>Gets or sets the width of the temperature line.</summary>
    public double LineWidth
    {
        get { return GetValue(LineWidthProperty); }
        set { SetValue(LineWidthProperty, value); }
    }

    /// <summary>Gets or sets the highest number of bars. A small graph combines several readings in one bar. Zero draws a bar for each reading.</summary>
    public int MaximumBars
    {
        get { return GetValue(MaximumBarsProperty); }
        set { SetValue(MaximumBarsProperty, value); }
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        IReadOnlyList<GraphSample> samples = Samples;
        Size size = Bounds.Size;

        if (samples == null || samples.Count == 0 || size.Width <= 0 || size.Height <= 0)
            return;

        if (MaximumBars > 0)
            samples = Combine(samples, HeroCardViewModel.GraphSpan / MaximumBars);

        double pointsPerSecond = size.Width / HeroCardViewModel.GraphSpan.TotalSeconds;
        DateTime end = samples[^1].Time;

        // Readings arrive at the interval from the settings, so the bars take their width from it.
        double interval = MaximumBars > 0
            ? HeroCardViewModel.GraphSpan.TotalSeconds / MaximumBars
            : samples.Count > 1
                ? (end - samples[0].Time).TotalSeconds / (samples.Count - 1)
                : 1;
        double pitch = Math.Max(2, interval * pointsPerSecond);

        double GetX(GraphSample sample) => size.Width - pitch / 2 - (end - sample.Time).TotalSeconds * pointsPerSecond;
        double GetY(float value) => size.Height * (1 - Math.Clamp(value, 0, 100) / 100);

        using DrawingContext.PushedState clip = context.PushClip(new Rect(size));

        using (context.PushOpacity(0.6))
        {
            foreach (GraphSample sample in samples)
            {
                if (sample.Load is not { } load)
                    continue;

                double y = GetY(load);
                context.FillRectangle(LoadBrush, new Rect(GetX(sample) - pitch * BarShare / 2, y, pitch * BarShare, size.Height - y));
            }
        }

        StreamGeometry line = new();
        bool hasLine = false;

        using (StreamGeometryContext path = line.Open())
        {
            bool isOpen = false;

            foreach (GraphSample sample in samples)
            {
                // Leave a gap where the temperature could not be read.
                if (sample.Temperature is not { } temperature)
                {
                    if (isOpen)
                        path.EndFigure(false);

                    isOpen = false;
                    continue;
                }

                Point point = new(GetX(sample), GetY(temperature));

                if (isOpen)
                {
                    path.LineTo(point);
                    hasLine = true;
                }
                else
                {
                    path.BeginFigure(point, false);
                    isOpen = true;
                }
            }

            if (isOpen)
            {
                // The newest value reaches the edge instead of ending in the middle of its bar.
                path.LineTo(new Point(size.Width, GetY(samples[^1].Temperature.Value)));
                path.EndFigure(false);
            }
        }

        if (!hasLine)
            return;

        context.DrawGeometry(null, new Pen(EdgeBrush, LineWidth + 2 * EdgeWidth, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), line);
        context.DrawGeometry(null, new Pen(TemperatureBrush, LineWidth, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), line);
    }
    /// <summary>
    /// Averages the readings of equal time spans. The spans start at fixed times, so that finished bars keep their height.
    /// </summary>
    private static GraphSample[] Combine(IReadOnlyList<GraphSample> samples, TimeSpan span)
    {
        return samples.GroupBy(sample => sample.Time.Ticks / span.Ticks)
            .Select(group => new GraphSample(new DateTime(group.Key * span.Ticks),
                group.Average(sample => sample.Load),
                group.Average(sample => sample.Temperature)))
            .ToArray();
    }
}
