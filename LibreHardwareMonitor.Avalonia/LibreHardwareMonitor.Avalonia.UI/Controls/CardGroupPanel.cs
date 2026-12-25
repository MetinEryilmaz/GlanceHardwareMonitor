// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Joins the cards of a group without space between them. Cards in one row share its height, cards below each other keep their own.
/// </summary>
public sealed class CardGroupPanel : Panel
{
    /// <summary>Defines the <see cref="IsStacked"/> property.</summary>
    public static readonly StyledProperty<bool> IsStackedProperty = AvaloniaProperty.Register<CardGroupPanel, bool>(nameof(IsStacked));

    static CardGroupPanel()
    {
        AffectsMeasure<CardGroupPanel>(IsStackedProperty);
    }

    /// <summary>Gets or sets whether the cards stand below each other.</summary>
    public bool IsStacked
    {
        get { return GetValue(IsStackedProperty); }
        set { SetValue(IsStackedProperty, value); }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children.Count == 0)
            return default;

        double width = IsStacked ? availableSize.Width : availableSize.Width / Children.Count;

        foreach (Control child in Children)
            child.Measure(new Size(width, double.PositiveInfinity));

        return IsStacked
            ? new Size(Children.Max(child => child.DesiredSize.Width), Children.Sum(child => child.DesiredSize.Height))
            : new Size(Children.Max(child => child.DesiredSize.Width) * Children.Count, Children.Max(child => child.DesiredSize.Height));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double place = 0;

        foreach (Control child in Children)
        {
            Rect bounds = IsStacked
                ? new Rect(0, place, finalSize.Width, child.DesiredSize.Height)
                : new Rect(place, 0, finalSize.Width / Children.Count, finalSize.Height);

            child.Arrange(bounds);
            place += IsStacked ? bounds.Height : bounds.Width;
        }

        return finalSize;
    }
}
