// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Places widgets on a grid with fixed columns. Joined cards take several columns, and later widgets fill the gaps before them.
/// </summary>
public sealed class WidgetPanel : Panel
{
    /// <summary>Defines the <see cref="Columns"/> property.</summary>
    public static readonly StyledProperty<int> ColumnsProperty = AvaloniaProperty.Register<WidgetPanel, int>(nameof(Columns), 1);

    /// <summary>Defines the <see cref="ColumnWidth"/> property.</summary>
    public static readonly StyledProperty<double> ColumnWidthProperty = AvaloniaProperty.Register<WidgetPanel, double>(nameof(ColumnWidth), 100);

    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<WidgetPanel, double>(nameof(Spacing));

    private readonly List<(Control Child, int Row, int Column, double Width)> _places = new();
    private readonly List<double> _rowHeights = new();

    static WidgetPanel()
    {
        AffectsMeasure<WidgetPanel>(ColumnsProperty, ColumnWidthProperty, SpacingProperty);
    }

    /// <summary>Gets or sets the number of columns.</summary>
    public int Columns
    {
        get { return GetValue(ColumnsProperty); }
        set { SetValue(ColumnsProperty, value); }
    }

    /// <summary>Gets or sets the width of a column.</summary>
    public double ColumnWidth
    {
        get { return GetValue(ColumnWidthProperty); }
        set { SetValue(ColumnWidthProperty, value); }
    }

    /// <summary>Gets or sets the space between the widgets.</summary>
    public double Spacing
    {
        get { return GetValue(SpacingProperty); }
        set { SetValue(SpacingProperty, value); }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        _places.Clear();
        _rowHeights.Clear();

        List<bool[]> usedCells = new();
        int usedColumns = 0;

        foreach (Control child in Children)
        {
            int span = Math.Clamp(child.DataContext is PartCardGroup group ? group.Columns : 1, 1, Columns);
            (int row, int column) = TakeFirstGap(usedCells, span);
            double width = span * (ColumnWidth + Spacing) - Spacing;

            child.Measure(new Size(width, double.PositiveInfinity));
            _places.Add((child, row, column, width));
            usedColumns = Math.Max(usedColumns, column + span);

            while (_rowHeights.Count <= row)
                _rowHeights.Add(0);

            _rowHeights[row] = Math.Max(_rowHeights[row], child.DesiredSize.Height);
        }

        return _places.Count == 0
            ? default
            : new Size(usedColumns * (ColumnWidth + Spacing) - Spacing, _rowHeights.Sum() + Spacing * (_rowHeights.Count - 1));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach ((Control child, int row, int column, double width) in _places)
            child.Arrange(new Rect(column * (ColumnWidth + Spacing), _rowHeights.Take(row).Sum() + row * Spacing, width, _rowHeights[row]));

        return finalSize;
    }

    /// <summary>
    /// Finds the first free cells in reading order and marks them as used.
    /// </summary>
    private (int Row, int Column) TakeFirstGap(List<bool[]> usedCells, int span)
    {
        for (int row = 0;; row++)
        {
            if (row == usedCells.Count)
                usedCells.Add(new bool[Columns]);

            for (int column = 0; column + span <= Columns; column++)
            {
                Span<bool> cells = usedCells[row].AsSpan(column, span);

                if (cells.Contains(true))
                    continue;

                cells.Fill(true);
                return (row, column);
            }
        }
    }
}
