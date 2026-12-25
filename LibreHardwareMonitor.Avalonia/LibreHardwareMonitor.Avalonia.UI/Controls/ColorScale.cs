// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Shows colours side by side. Equal neighbours look like one wide field.
/// </summary>
public sealed class ColorScale : Control
{
    /// <summary>Defines the <see cref="Colors"/> property.</summary>
    public static readonly StyledProperty<IReadOnlyList<string>> ColorsProperty = AvaloniaProperty.Register<ColorScale, IReadOnlyList<string>>(nameof(Colors));

    static ColorScale()
    {
        AffectsRender<ColorScale>(ColorsProperty);
    }

    /// <summary>Gets or sets the colours as hexadecimal values.</summary>
    public IReadOnlyList<string> Colors
    {
        get { return GetValue(ColorsProperty); }
        set { SetValue(ColorsProperty, value); }
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        if (Colors is not { Count: > 0 } colors)
            return;

        // Whole pixels leave no gaps between the fields.
        double Edge(int index) => Math.Round(Bounds.Width * index / colors.Count);

        for (int start = 0, end; start < colors.Count; start = end)
        {
            for (end = start + 1; end < colors.Count && colors[end] == colors[start];)
                end++;

            context.FillRectangle(new SolidColorBrush(Color.Parse(colors[start])), new Rect(Edge(start), 0, Edge(end) - Edge(start), Bounds.Height));
        }
    }
}
