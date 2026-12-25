// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Places its children between the edges by percent. 0 is the left or the upper edge, 100 the opposite one.
/// </summary>
public sealed class PositionPanel : Panel
{
    /// <summary>Defines the <see cref="Horizontal"/> property.</summary>
    public static readonly StyledProperty<double> HorizontalProperty = AvaloniaProperty.Register<PositionPanel, double>(nameof(Horizontal));

    /// <summary>Defines the <see cref="Vertical"/> property.</summary>
    public static readonly StyledProperty<double> VerticalProperty = AvaloniaProperty.Register<PositionPanel, double>(nameof(Vertical));

    static PositionPanel()
    {
        AffectsArrange<PositionPanel>(HorizontalProperty, VerticalProperty);
    }

    /// <summary>Gets or sets the place between the left and the right edge in percent.</summary>
    public double Horizontal
    {
        get { return GetValue(HorizontalProperty); }
        set { SetValue(HorizontalProperty, value); }
    }

    /// <summary>Gets or sets the place between the upper and the lower edge in percent.</summary>
    public double Vertical
    {
        get { return GetValue(VerticalProperty); }
        set { SetValue(VerticalProperty, value); }
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (Control child in Children)
        {
            Size size = child.DesiredSize;
            child.Arrange(new Rect(Math.Max(0, finalSize.Width - size.Width) * Horizontal / 100, Math.Max(0, finalSize.Height - size.Height) * Vertical / 100, size.Width, size.Height));
        }

        return finalSize;
    }
}
