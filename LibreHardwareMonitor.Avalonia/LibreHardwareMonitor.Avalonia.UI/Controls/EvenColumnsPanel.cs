// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Places its children in columns with equal width. Uses fewer columns when the widest child would not fit.
/// </summary>
public sealed class EvenColumnsPanel : Panel
{
    /// <summary>Defines the <see cref="MaximumColumns"/> property.</summary>
    public static readonly StyledProperty<int> MaximumColumnsProperty = AvaloniaProperty.Register<EvenColumnsPanel, int>(nameof(MaximumColumns), 4);

    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<EvenColumnsPanel, double>(nameof(Spacing));

    private int _columns = 1;
    private double _rowHeight;

    static EvenColumnsPanel()
    {
        AffectsMeasure<EvenColumnsPanel>(MaximumColumnsProperty, SpacingProperty);
    }

    /// <summary>Gets or sets the highest number of columns.</summary>
    public int MaximumColumns
    {
        get { return GetValue(MaximumColumnsProperty); }
        set { SetValue(MaximumColumnsProperty, value); }
    }

    /// <summary>Gets or sets the space between the columns.</summary>
    public double Spacing
    {
        get { return GetValue(SpacingProperty); }
        set { SetValue(SpacingProperty, value); }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children.Count == 0)
            return default;

        foreach (Control child in Children)
            child.Measure(Size.Infinity);

        double widest = Children.Max(child => child.DesiredSize.Width);
        _rowHeight = Children.Max(child => child.DesiredSize.Height);
        _columns = double.IsInfinity(availableSize.Width)
            ? MaximumColumns
            : (int)Math.Clamp((availableSize.Width + Spacing) / (widest + Spacing), 1, MaximumColumns);

        return new Size(Math.Min(availableSize.Width, _columns * (widest + Spacing) - Spacing), GetRowCount() * _rowHeight);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double width = Math.Max(0, (finalSize.Width + Spacing) / _columns - Spacing);

        for (int index = 0; index < Children.Count; index++)
            Children[index].Arrange(new Rect(index % _columns * (width + Spacing), index / _columns * _rowHeight, width, _rowHeight));

        return finalSize;
    }

    private int GetRowCount() => (Children.Count + _columns - 1) / _columns;
}
