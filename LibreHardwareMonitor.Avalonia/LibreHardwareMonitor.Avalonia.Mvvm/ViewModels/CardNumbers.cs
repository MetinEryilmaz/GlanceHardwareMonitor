// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.ComponentModel;

using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// One reading on a card or on the taskbar.
/// </summary>
/// <param name="Text">The text. A null value leaves the place empty.</param>
/// <param name="Color">The colour as a hexadecimal value.</param>
/// <param name="IsTemperature">Whether it is the temperature of the part. It stays at the left.</param>
/// <param name="Label">The name in front of the reading in the rows of a detailed card.</param>
public sealed record CardNumber(string Text, string Color, bool IsTemperature = false, string Label = null)
{
    /// <summary>
    /// A place without a number.
    /// </summary>
    public static CardNumber Empty => new(null, ThemePalette.Current.Text);
}

/// <summary>
/// A place for a reading that stays while the reading changes.
/// </summary>
public sealed class CardNumberSlot : ObservableObject
{
    private CardNumber _number;

    /// <summary>Gets the reading.</summary>
    public CardNumber Number
    {
        get { return _number; }
        private set { SetProperty(ref _number, value); }
    }

    /// <summary>
    /// Shows new readings. Keeps the places if their number stays the same.
    /// </summary>
    /// <param name="slots">The current places.</param>
    /// <param name="numbers">The new readings.</param>
    /// <returns>The places for the new readings.</returns>
    internal static IReadOnlyList<CardNumberSlot> Update(IReadOnlyList<CardNumberSlot> slots, IReadOnlyList<CardNumber> numbers)
    {
        if (slots.Count != numbers.Count)
            slots = numbers.Select(_ => new CardNumberSlot()).ToArray();

        for (int i = 0; i < numbers.Count; i++)
            slots[i].Number = numbers[i];

        return slots;
    }
}

/// <summary>
/// Rows of a detailed card below each other.
/// </summary>
/// <param name="Rows">The rows.</param>
public sealed record CardRowColumn(IReadOnlyList<CardNumberSlot> Rows);

/// <summary>
/// Two numbers on top of each other.
/// </summary>
public sealed class TaskbarColumn : ObservableObject
{
    private CardNumber _upper;
    private CardNumber _lower;

    /// <summary>Gets the upper number.</summary>
    public CardNumber Upper
    {
        get { return _upper; }
        internal set { SetProperty(ref _upper, value); }
    }

    /// <summary>Gets the lower number. A null value indicates that there is no second row.</summary>
    public CardNumber Lower
    {
        get { return _lower; }
        internal set { SetProperty(ref _lower, value); }
    }
}

/// <summary>
/// Two parts on top of each other.
/// </summary>
public sealed class PartCardPair : ObservableObject
{
    private IReadOnlyList<TaskbarColumn> _columns = [];

    /// <summary>
    /// Creates the pair.
    /// </summary>
    /// <param name="upper">The upper part.</param>
    /// <param name="lower">The lower part. A null value indicates that there is none.</param>
    internal PartCardPair(PartCardViewModel upper, PartCardViewModel lower)
    {
        Upper = upper;
        Lower = lower;
    }

    /// <summary>Gets the upper part.</summary>
    public PartCardViewModel Upper { get; }

    /// <summary>Gets the lower part.</summary>
    public PartCardViewModel Lower { get; }

    /// <summary>Gets whether the upper part has a label.</summary>
    public bool HasUpperLabel { get; internal init; }

    /// <summary>Gets whether the lower part has a label.</summary>
    public bool HasLowerLabel { get; internal init; }

    /// <summary>Gets whether one of the parts has a label.</summary>
    public bool HasLabels => HasUpperLabel || HasLowerLabel;

    /// <summary>Gets whether the upper part has a small graph.</summary>
    public bool HasUpperGraph { get; internal init; }

    /// <summary>Gets whether the lower part has a small graph.</summary>
    public bool HasLowerGraph { get; internal init; }

    /// <summary>Gets whether one of the parts has a small graph.</summary>
    public bool HasGraphs => HasUpperGraph || HasLowerGraph;

    /// <summary>Gets whether a line separates the parts from the ones on their left.</summary>
    public bool HasSeparator { get; internal init; }

    /// <summary>Gets the numbers from left to right.</summary>
    public IReadOnlyList<TaskbarColumn> Columns
    {
        get { return _columns; }
        private set { SetProperty(ref _columns, value); }
    }

    /// <summary>
    /// Shows the current numbers of both parts.
    /// </summary>
    internal void Update()
    {
        IReadOnlyList<CardNumber> upper = Upper.Content?.Numbers ?? [];
        IReadOnlyList<CardNumber> lower = Lower?.Content?.Numbers ?? [];
        int count = Math.Max(upper.Count, lower.Count);

        // The same columns keep their widths.
        if (Columns.Count != count)
            Columns = Enumerable.Range(0, count).Select(_ => new TaskbarColumn()).ToArray();

        for (int i = 0; i < count; i++)
        {
            Columns[i].Upper = GetCell(upper, i, count);
            Columns[i].Lower = Lower == null ? null : GetCell(lower, i, count);
        }
    }

    /// <summary>
    /// Keeps a temperature at the left and all other numbers at the right.
    /// </summary>
    private static CardNumber GetCell(IReadOnlyList<CardNumber> cells, int column, int count)
    {
        int empty = count - cells.Count;

        if (cells.Count > 0 && cells[0].IsTemperature)
            return column == 0 ? cells[0] : column <= empty ? CardNumber.Empty : cells[column - empty];

        return column < empty ? CardNumber.Empty : cells[column - empty];
    }
}
