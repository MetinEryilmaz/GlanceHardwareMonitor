// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// Everything that a card shows at one moment.
/// </summary>
public sealed record PartCardContent
{
    /// <summary>Gets the label for the standard and the detailed card.</summary>
    public string Label { get; init; }

    /// <summary>Gets the label for the compact card.</summary>
    public string ShortLabel { get; init; }

    /// <summary>Gets whether the card has a label.</summary>
    public bool HasLabel { get; init; }

    /// <summary>Gets whether the card has a bar or a graph.</summary>
    public bool HasGraph { get; init; }

    /// <summary>Gets the large number.</summary>
    public string Value { get; init; }

    /// <summary>Gets the unit of the large number.</summary>
    public string Unit { get; init; }

    /// <summary>Gets the colour of the large number as a hexadecimal value.</summary>
    public string ValueColor { get; init; }

    /// <summary>Gets whether the large number is long and needs a smaller font.</summary>
    public bool IsLong { get; init; }

    /// <summary>Gets the numbers of the compact card and of the taskbar.</summary>
    public IReadOnlyList<CardNumber> Numbers { get; init; } = [];

    /// <summary>Gets the readings beside the large number.</summary>
    public IReadOnlyList<CardNumber> Notes { get; init; } = [];

    /// <summary>Gets the rows of the detailed card.</summary>
    public IReadOnlyList<CardNumber> Rows { get; init; } = [];

    /// <summary>Gets the length of the bar in percent.</summary>
    public double Fill { get; init; }

    /// <summary>Gets the points of the graph from 0 to 100, oldest first.</summary>
    public IReadOnlyList<GraphSample> Samples { get; init; }

    /// <summary>Gets what the line of the graph shows. A null value indicates that there is no line.</summary>
    public string LineName { get; init; }

    /// <summary>Gets whether the line ends at or above the limit.</summary>
    public bool IsLineHot { get; init; }

    /// <summary>Gets what the bars of the graph show.</summary>
    public string BarName { get; init; }
}

/// <summary>
/// One card of the overlay or of the widgets.
/// </summary>
public sealed class PartCardViewModel : ObservableObject
{
    private PartCardContent _content;
    private readonly int _rowsPerColumn;
    private string _color;
    private string _background;
    private IReadOnlyList<CardNumberSlot> _numbers = [];
    private IReadOnlyList<CardNumberSlot> _notes = [];
    private IReadOnlyList<CardNumberSlot> _rows = [];
    private IReadOnlyList<CardRowColumn> _rowColumns = [];

    /// <summary>
    /// Creates a card.
    /// </summary>
    /// <param name="part">The part that the card shows.</param>
    /// <param name="rowsPerColumn">The number of rows of the detailed card before another column starts.</param>
    public PartCardViewModel(HardwarePart part, int rowsPerColumn)
    {
        Part = part;
        _rowsPerColumn = rowsPerColumn;
    }

    /// <summary>Gets the part that the card shows.</summary>
    public HardwarePart Part { get; }

    /// <summary>Gets the colour of the part as a hexadecimal value.</summary>
    public string Color
    {
        get { return _color; }
        private set { SetProperty(ref _color, value); }
    }

    /// <summary>Gets the background as a hexadecimal value with transparency.</summary>
    public string Background
    {
        get { return _background; }
        private set { SetProperty(ref _background, value); }
    }

    /// <summary>Gets what the card shows.</summary>
    public PartCardContent Content
    {
        get { return _content; }
        internal set
        {
            SetProperty(ref _content, value);

            Numbers = CardNumberSlot.Update(Numbers, value.Numbers);
            Notes = CardNumberSlot.Update(Notes, value.Notes);

            IReadOnlyList<CardNumberSlot> rows = CardNumberSlot.Update(_rows, value.Rows);

            if (rows != _rows)
                RowColumns = rows.Chunk(_rowsPerColumn).Select(column => new CardRowColumn(column)).ToArray();

            _rows = rows;
        }
    }

    /// <summary>Gets the numbers of the compact card.</summary>
    public IReadOnlyList<CardNumberSlot> Numbers
    {
        get { return _numbers; }
        private set { SetProperty(ref _numbers, value); }
    }

    /// <summary>Gets the readings beside the large number.</summary>
    public IReadOnlyList<CardNumberSlot> Notes
    {
        get { return _notes; }
        private set { SetProperty(ref _notes, value); }
    }

    /// <summary>Gets the rows of the detailed card in columns.</summary>
    public IReadOnlyList<CardRowColumn> RowColumns
    {
        get { return _rowColumns; }
        private set { SetProperty(ref _rowColumns, value); }
    }

    /// <summary>
    /// Shows the current colours.
    /// </summary>
    /// <param name="settings">The preferences.</param>
    internal void RefreshColors(CardSettings settings)
    {
        ThemePalette palette = ThemePalette.Current;

        // A little of the part's colour is mixed into the background. More of it would turn a chosen colour grey.
        bool isStrong = Part == HardwarePart.VideoMemory && settings.Style.BackgroundColor == null;
        Color = settings.Style.GetColor(Part);
        Background = HexColor.Mix(settings.Style.GetBackgroundColor(), Color, isStrong ? palette.VideoMemoryTint : palette.CardTint, settings.Transparency);
    }
}

/// <summary>
/// Cards that belong together, such as the graphics card and its memory.
/// </summary>
/// <param name="Cards">The cards in reading order.</param>
/// <param name="Columns">The number of cards side by side in a widget.</param>
public sealed record PartCardGroup(IReadOnlyList<PartCardViewModel> Cards, int Columns);

/// <summary>
/// The cards of the overlay, of the widgets or of the taskbar display.
/// </summary>
public sealed class PartCardsViewModel : ObservableObject
{
    private CardSettings _settings;

    /// <summary>Gets the preferences.</summary>
    public CardSettings Settings => _settings;

    /// <summary>Gets the groups of cards from left to right.</summary>
    public ObservableCollection<PartCardGroup> Groups { get; } = new();

    /// <summary>Gets the cards from top to bottom in columns of two for the taskbar.</summary>
    public IReadOnlyList<PartCardPair> Pairs { get; private set; }

    /// <summary>Gets whether each card is one line.</summary>
    public bool IsCompact => _settings.Detail == CardDetail.Compact;

    /// <summary>Gets whether each card has a large number and a bar.</summary>
    public bool IsStandard => _settings.Detail == CardDetail.Standard;

    /// <summary>Gets whether each card has more numbers and a graph.</summary>
    public bool IsDetailed => _settings.Detail == CardDetail.Detailed;

    /// <summary>Gets whether pictures replace the labels.</summary>
    public bool HasIcons => _settings.Labels == PartLabelStyle.Icons;

    /// <summary>Gets whether the small graphs on the taskbar show the last minute instead of the current value.</summary>
    public bool HasHistory => _settings is TaskbarSettings { Graph: TaskbarGraph.History };

    /// <summary>Gets whether two parts stand on top of each other on the taskbar.</summary>
    public bool HasTwoRows => Pairs.Any(pair => pair.Lower != null);

    /// <summary>Gets whether a line separates the two rows on the taskbar.</summary>
    public bool HasRowSeparator => HasTwoRows && _settings is TaskbarSettings { HasRowSeparator: true };

    /// <summary>Gets the number of columns of the widgets. A third one keeps the largest cards from filling the height of the screen.</summary>
    public int Columns => _settings.Detail switch
    {
        CardDetail.Compact => 1,
        CardDetail.Detailed when Groups.Sum(group => group.Cards.Count) > 6 => 3,
        _ => 2
    };

    /// <summary>Gets the width of one column of the widgets.</summary>
    public double ColumnWidth => _settings.Detail switch
    {
        CardDetail.Compact => 280,
        CardDetail.Standard => 196,
        _ => 360
    };

    /// <summary>Gets the space between the widgets.</summary>
    public double Spacing => IsCompact ? 8 : 14;

    /// <summary>Gets the size as a factor.</summary>
    public double Scale => _settings.Size / 100.0;

    /// <summary>
    /// Creates the cards.
    /// </summary>
    /// <param name="settings">The preferences.</param>
    internal PartCardsViewModel(CardSettings settings)
    {
        Apply(settings);
    }

    /// <summary>
    /// Uses new preferences.
    /// </summary>
    internal void Apply(CardSettings settings)
    {
        CardSettings previous = _settings;
        _settings = settings;

        // Other preferences only change the look or the place of the existing cards.
        if (previous == null || !HasSameCards(previous, settings))
        {
            Groups.Clear();

            OnPropertyChanged(nameof(IsCompact));
            OnPropertyChanged(nameof(IsStandard));
            OnPropertyChanged(nameof(IsDetailed));
            OnPropertyChanged(nameof(HasIcons));
            OnPropertyChanged(nameof(HasHistory));

            // The overlay has a fixed height, widgets can grow.
            int rowsPerColumn = settings is OverlaySettings ? 3 : int.MaxValue;
            List<PartCardViewModel[]> groups = [];

            foreach (HardwarePart part in settings.Items.Select(item => item.Part).Where(settings.HasCard))
            {
                PartCardViewModel card = new(part, rowsPerColumn);

                // The graphics card and its memory are joined while they stand side by side.
                if (part is HardwarePart.Graphics or HardwarePart.VideoMemory && groups.Count > 0 && groups[^1][^1].Part is HardwarePart.Graphics or HardwarePart.VideoMemory)
                    groups[^1] = [.. groups[^1], card];
                else
                    groups.Add([card]);
            }

            foreach (PartCardViewModel[] cards in groups)
                Groups.Add(new PartCardGroup(cards, IsCompact ? 1 : cards.Length));

            bool Has(PartCardViewModel card, CardInfo info) => card != null && settings.GetInfo(card.Part).HasFlag(info);

            Pairs = settings is not TaskbarSettings taskbar
                ? []
                : Groups.SelectMany(group => group.Cards)
                    .Chunk(taskbar.Rows == TaskbarRows.One ? 1 : 2)
                    .Select((cards, index) => (Upper: cards[0], Lower: cards.ElementAtOrDefault(1), Index: index))
                    .Select(cards => new PartCardPair(cards.Upper, cards.Lower)
                    {
                        HasUpperLabel = Has(cards.Upper, CardInfo.Label),
                        HasLowerLabel = Has(cards.Lower, CardInfo.Label),
                        HasUpperGraph = Has(cards.Upper, CardInfo.Graph),
                        HasLowerGraph = Has(cards.Lower, CardInfo.Graph),
                        HasSeparator = taskbar.HasSeparators && cards.Index > 0
                    })
                    .ToArray();

            OnPropertyChanged(nameof(Pairs));
            OnPropertyChanged(nameof(Columns));
            OnPropertyChanged(nameof(ColumnWidth));
            OnPropertyChanged(nameof(Spacing));
        }

        RefreshColors();
        OnPropertyChanged(nameof(HasRowSeparator));
        OnPropertyChanged(nameof(Scale));
    }

    /// <summary>
    /// Shows the colours of the current theme and preferences.
    /// </summary>
    internal void RefreshColors()
    {
        foreach (PartCardViewModel card in Groups.SelectMany(group => group.Cards))
            card.RefreshColors(_settings);

        OnPropertyChanged(nameof(Settings));
    }

    /// <summary>
    /// Shows new readings.
    /// </summary>
    internal void Update(PartReadings readings)
    {
        foreach (PartCardViewModel card in Groups.SelectMany(group => group.Cards))
            card.Content = readings.CreateContent(card.Part, _settings);

        foreach (PartCardPair pair in Pairs)
            pair.Update();
    }

    /// <summary>
    /// Checks whether two sets of preferences lead to the same cards with the same kinds of numbers.
    /// </summary>
    private static bool HasSameCards(CardSettings first, CardSettings second) =>
        first.Detail == second.Detail &&
        first.Labels == second.Labels &&
        first.MemoryFormat == second.MemoryFormat &&
        first.VideoMemoryFormat == second.VideoMemoryFormat &&
        (first as TaskbarSettings)?.Rows == (second as TaskbarSettings)?.Rows &&
        (first as TaskbarSettings)?.Graph == (second as TaskbarSettings)?.Graph &&
        (first as TaskbarSettings)?.HasSeparators == (second as TaskbarSettings)?.HasSeparators &&
        first.Items.SequenceEqual(second.Items) &&
        first.Items.All(item => first.IsShown(item.Part) == second.IsShown(item.Part));
}
