// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Places two children side by side with equal height. Stacks them when the space is too narrow.
/// </summary>
public sealed class TwoColumnPanel : Panel
{
    /// <summary>Defines the <see cref="SideWidth"/> property.</summary>
    public static readonly StyledProperty<double> SideWidthProperty = AvaloniaProperty.Register<TwoColumnPanel, double>(nameof(SideWidth));

    /// <summary>Defines the <see cref="StackBelow"/> property.</summary>
    public static readonly StyledProperty<double> StackBelowProperty = AvaloniaProperty.Register<TwoColumnPanel, double>(nameof(StackBelow), 700);

    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<TwoColumnPanel, double>(nameof(Spacing), 16);

    static TwoColumnPanel()
    {
        AffectsMeasure<TwoColumnPanel>(SideWidthProperty, StackBelowProperty, SpacingProperty);
    }

    /// <summary>Gets or sets the width of the second child. Zero gives both children the same width.</summary>
    public double SideWidth
    {
        get { return GetValue(SideWidthProperty); }
        set { SetValue(SideWidthProperty, value); }
    }

    /// <summary>Gets or sets the width below which the children are stacked.</summary>
    public double StackBelow
    {
        get { return GetValue(StackBelowProperty); }
        set { SetValue(StackBelowProperty, value); }
    }

    /// <summary>Gets or sets the space between the children.</summary>
    public double Spacing
    {
        get { return GetValue(SpacingProperty); }
        set { SetValue(SpacingProperty, value); }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        List<Control> visible = GetVisibleChildren();
        double width = 0;
        double height = 0;
        bool isStacked = IsStacked(availableSize.Width, visible.Count);

        for (int index = 0; index < visible.Count; index++)
        {
            double childWidth = isStacked ? availableSize.Width : GetColumnWidth(availableSize.Width, index);
            visible[index].Measure(new Size(childWidth, double.PositiveInfinity));
            Size desired = visible[index].DesiredSize;

            width = isStacked ? Math.Max(width, desired.Width) : width + desired.Width + (index > 0 ? Spacing : 0);
            height = isStacked ? height + desired.Height + (index > 0 ? Spacing : 0) : Math.Max(height, desired.Height);
        }

        return new Size(double.IsInfinity(availableSize.Width) ? width : availableSize.Width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        List<Control> visible = GetVisibleChildren();
        bool isStacked = IsStacked(finalSize.Width, visible.Count);
        double offset = 0;

        for (int index = 0; index < visible.Count; index++)
        {
            if (isStacked)
            {
                double height = visible[index].DesiredSize.Height;
                visible[index].Arrange(new Rect(0, offset, finalSize.Width, height));
                offset += height + Spacing;
            }
            else
            {
                double width = GetColumnWidth(finalSize.Width, index);
                visible[index].Arrange(new Rect(offset, 0, width, finalSize.Height));
                offset += width + Spacing;
            }
        }

        return finalSize;
    }

    private List<Control> GetVisibleChildren() => Children.Where(child => child.IsVisible).ToList();

    private bool IsStacked(double width, int count) => count < 2 || width < StackBelow;

    private double GetColumnWidth(double width, int index)
    {
        if (double.IsInfinity(width))
            return width;

        double side = SideWidth > 0 ? SideWidth : (width - Spacing) / 2;

        return Math.Max(0, index == 0 ? width - Spacing - side : side);
    }
}
