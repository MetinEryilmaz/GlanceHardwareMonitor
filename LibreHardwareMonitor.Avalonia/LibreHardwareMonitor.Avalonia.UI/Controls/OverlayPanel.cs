// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Places cards side by side and starts a new row when they do not fit. Remembers the largest width of each card,
/// so that nothing moves when a number gets shorter.
/// </summary>
public sealed class OverlayPanel : Panel, ISteadySize
{
    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<OverlayPanel, double>(nameof(Spacing));

    /// <summary>Defines the <see cref="Stretch"/> property.</summary>
    public static readonly StyledProperty<bool> StretchProperty = AvaloniaProperty.Register<OverlayPanel, bool>(nameof(Stretch));

    /// <summary>Defines the <see cref="PreferredWidth"/> property.</summary>
    public static readonly StyledProperty<double> PreferredWidthProperty = AvaloniaProperty.Register<OverlayPanel, double>(nameof(PreferredWidth));

    private readonly Dictionary<Control, double> _widths = new();
    private readonly List<Row> _rows = new();

    static OverlayPanel()
    {
        AffectsMeasure<OverlayPanel>(SpacingProperty, StretchProperty, PreferredWidthProperty);
    }

    /// <summary>Gets or sets the space between the cards.</summary>
    public double Spacing
    {
        get { return GetValue(SpacingProperty); }
        set { SetValue(SpacingProperty, value); }
    }

    /// <summary>Gets or sets whether the cards of a row grow until they fill it.</summary>
    public bool Stretch
    {
        get { return GetValue(StretchProperty); }
        set { SetValue(StretchProperty, value); }
    }

    /// <summary>Gets or sets the width that growing cards fill if there is enough space.</summary>
    public double PreferredWidth
    {
        get { return GetValue(PreferredWidthProperty); }
        set { SetValue(PreferredWidthProperty, value); }
    }

    /// <inheritdoc/>
    void ISteadySize.Forget()
    {
        _widths.Clear();
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        _rows.Clear();

        foreach (Control removed in _widths.Keys.Except(Children).ToList())
            _widths.Remove(removed);

        Row row = null;

        foreach (Control child in Children)
        {
            child.Measure(Size.Infinity);
            double width = _widths[child] = Math.Max(_widths.GetValueOrDefault(child), Math.Ceiling(child.DesiredSize.Width));

            if (row == null || row.Width + Spacing + width > availableSize.Width)
                _rows.Add(row = new Row());
            else
                row.Width += Spacing;

            row.Children.Add(child);
            row.Width += width;
            row.Height = Math.Max(row.Height, child.DesiredSize.Height);
        }

        if (_rows.Count == 0)
            return default;

        double total = _rows.Max(item => item.Width);

        if (Stretch)
            total = Math.Max(total, Math.Min(PreferredWidth, availableSize.Width));

        return new Size(total, _rows.Sum(item => item.Height) + Spacing * (_rows.Count - 1));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double y = 0;
        double maximumGrowth = double.PositiveInfinity;

        foreach (Row row in _rows)
        {
            double free = Math.Max(0, finalSize.Width - row.Width);
            int weight = row.Children.Sum(GetWeight);

            // A single card on the next row grows no more than the cards above it.
            double growth = Stretch ? Math.Min(maximumGrowth, free / weight) : 0;
            double height = _rows.Count == 1 ? Math.Max(row.Height, finalSize.Height) : row.Height;
            double x = (free - growth * weight) / 2;
            maximumGrowth = growth;

            foreach (Control child in row.Children)
            {
                double width = _widths[child] + growth * GetWeight(child);

                // Whole pixels keep the last card from sticking out, because rounding would otherwise add up.
                double left = Math.Round(x);
                child.Arrange(new Rect(left, y, Math.Round(x + width) - left, height));
                x += width + Spacing;
            }

            y += height + Spacing;
        }

        return finalSize;
    }

    /// <summary>
    /// Gets how much a child grows compared with the others. A group grows with each of its cards.
    /// </summary>
    private static int GetWeight(Control child) => child.DataContext is PartCardGroup group ? group.Cards.Count : 1;

    private sealed class Row
    {
        public List<Control> Children { get; } = new();

        public double Width { get; set; }

        public double Height { get; set; }
    }
}
