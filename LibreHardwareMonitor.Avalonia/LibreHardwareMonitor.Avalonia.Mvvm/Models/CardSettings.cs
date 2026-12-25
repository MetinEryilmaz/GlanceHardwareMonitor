// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Serialization;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Holds the preferences that the overlay and the widgets have in common. Each has its own values.
/// </summary>
public abstract record CardSettings
{
    /// <summary>The smallest size in percent.</summary>
    public const int MinimumSize = 70;

    /// <summary>The largest size in percent.</summary>
    public const int MaximumSize = 150;

    /// <summary>The highest transparency in percent.</summary>
    public const int MaximumTransparency = 90;

    /// <summary>Gets how much each card shows.</summary>
    public CardDetail Detail { get; init; } = CardDetail.Standard;

    /// <summary>Gets how the cards are labelled.</summary>
    public PartLabelStyle Labels { get; init; } = PartLabelStyle.Names;

    /// <summary>Gets the size in percent.</summary>
    public int Size { get; init; } = 100;

    /// <summary>Gets the transparency of the background in percent. The text stays solid.</summary>
    public int Transparency { get; init; } = 10;

    /// <summary>Gets how the used RAM is written.</summary>
    public AmountFormat MemoryFormat { get; init; } = AmountFormat.Percent;

    /// <summary>Gets how the used memory of the graphics card is written.</summary>
    public AmountFormat VideoMemoryFormat { get; init; } = AmountFormat.Used;

    /// <summary>Gets whether the processor is shown.</summary>
    public bool ShowProcessor { get; init; } = true;

    /// <summary>Gets whether the graphics card is shown.</summary>
    public bool ShowGraphics { get; init; } = true;

    /// <summary>Gets whether the memory of the graphics card is shown.</summary>
    public bool ShowVideoMemory { get; init; } = true;

    /// <summary>Gets whether the RAM is shown.</summary>
    public bool ShowMemory { get; init; } = true;

    /// <summary>Gets whether the system drive is shown.</summary>
    public bool ShowStorage { get; init; } = true;

    /// <summary>Gets whether the network is shown.</summary>
    public bool ShowNetwork { get; init; } = true;

    /// <summary>Gets whether the power is shown. A null value leaves the decision to the application.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ShowPower { get; init; }

    /// <summary>Gets the colours and the text style.</summary>
    public CardStyle Style { get; init; } = CardStyle.Original;

    /// <summary>Gets all parts in their order.</summary>
    public IReadOnlyList<CardItem> Items { get; init; }

    /// <summary>Gets the parts in their original order with their original choices.</summary>
    protected abstract IReadOnlyList<CardItem> DefaultItems { get; }

    /// <summary>
    /// Creates the original preferences.
    /// </summary>
    protected CardSettings()
    {
        Items = DefaultItems;
    }

    /// <summary>
    /// Gets everything that the card of a part can show at the current detail level.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <returns>The choices.</returns>
    public CardInfo GetAvailableInfo(HardwarePart part) => GetAvailableInfo(part, Detail);

    /// <summary>
    /// Gets what the card of a part shows at the current detail level.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <returns>The choice.</returns>
    public CardInfo GetInfo(HardwarePart part) => Items.FirstOrDefault(item => item.Part == part)?.Get(Detail) ?? CardInfo.None;

    /// <summary>
    /// Changes what the card of a part shows at the current detail level.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <param name="info">The new choice.</param>
    /// <returns>The changed settings.</returns>
    public CardSettings WithInfo(HardwarePart part, CardInfo info) =>
        this with { Items = Items.Select(item => item.Part == part ? item.With(Detail, info) : item).ToArray() };

    /// <summary>
    /// Moves a part to another place in the order.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <param name="steps">The number of places. A negative value moves the part towards the start.</param>
    /// <returns>The changed settings.</returns>
    public CardSettings WithMoved(HardwarePart part, int steps)
    {
        List<CardItem> items = [.. Items];
        int index = items.FindIndex(item => item.Part == part);

        if (index < 0)
            return this;

        CardItem moved = items[index];
        items.RemoveAt(index);
        items.Insert(Math.Clamp(index + steps, 0, items.Count), moved);

        return this with { Items = items };
    }

    /// <summary>
    /// Checks whether a part is switched on and has something to show.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <returns>Whether the part needs a card.</returns>
    public bool HasCard(HardwarePart part) => IsShown(part) && GetInfo(part) != CardInfo.None;

    /// <summary>
    /// Checks whether a part is shown.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <returns>Whether the part has a card.</returns>
    public virtual bool IsShown(HardwarePart part) => part switch
    {
        HardwarePart.Processor => ShowProcessor,
        HardwarePart.Graphics => ShowGraphics,
        HardwarePart.VideoMemory => ShowVideoMemory,
        HardwarePart.Memory => ShowMemory,
        HardwarePart.Storage => ShowStorage,
        HardwarePart.Network => ShowNetwork,
        HardwarePart.Power => ShowPower ?? false,
        _ => false
    };

    /// <summary>
    /// Shows or hides a part.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <param name="isShown">Whether the part has a card.</param>
    /// <returns>The changed settings.</returns>
    public virtual CardSettings WithPart(HardwarePart part, bool isShown) => part switch
    {
        HardwarePart.Processor => this with { ShowProcessor = isShown },
        HardwarePart.Graphics => this with { ShowGraphics = isShown },
        HardwarePart.VideoMemory => this with { ShowVideoMemory = isShown },
        HardwarePart.Memory => this with { ShowMemory = isShown },
        HardwarePart.Storage => this with { ShowStorage = isShown },
        HardwarePart.Network => this with { ShowNetwork = isShown },
        HardwarePart.Power => this with { ShowPower = isShown },
        _ => this
    };

    /// <summary>
    /// Moves values from a settings file into the supported range.
    /// </summary>
    /// <returns>The usable settings.</returns>
    public virtual CardSettings Normalize() => this with
    {
        Size = Math.Clamp(Size, MinimumSize, MaximumSize),
        Transparency = Math.Clamp(Transparency, 0, MaximumTransparency),
        Style = (Style ?? CardStyle.Original).Normalize(),
        Items = NormalizeItems()
    };

    /// <summary>
    /// Gets everything that the card of a part can show at a detail level.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <param name="detail">The detail level.</param>
    /// <returns>The choices.</returns>
    protected virtual CardInfo GetAvailableInfo(HardwarePart part, CardDetail detail)
    {
        CardInfo info = CardInfo.Label | CardInfo.Graph | part switch
        {
            HardwarePart.Frames => CardInfo.Frames | CardInfo.Average | CardInfo.Lowest | CardInfo.FrameTime,
            HardwarePart.Processor => CardInfo.Temperature | CardInfo.Load | CardInfo.Clock | CardInfo.Power | CardInfo.Fan,
            HardwarePart.Graphics => CardInfo.Temperature | CardInfo.HotSpot | CardInfo.Load | CardInfo.Clock | CardInfo.Power | CardInfo.Fan,
            HardwarePart.VideoMemory => CardInfo.Temperature | CardInfo.Used | CardInfo.Share | CardInfo.Free | CardInfo.Clock,
            HardwarePart.Memory => CardInfo.Used | CardInfo.Share | CardInfo.Free,
            HardwarePart.Storage => CardInfo.Temperature | CardInfo.Used | CardInfo.Busy | CardInfo.Read | CardInfo.Write,
            HardwarePart.Network => CardInfo.Download | CardInfo.Upload | CardInfo.Peak,
            _ => CardInfo.Power | CardInfo.ProcessorPower | CardInfo.GraphicsPower | CardInfo.Peak
        };

        // Only the detailed card has room for names.
        return part == HardwarePart.Memory && detail == CardDetail.Detailed ? info | CardInfo.Apps : info;
    }

    private CardItem[] NormalizeItems()
    {
        // A settings file can miss parts, contain them twice or name things that a card does not have.
        return (Items ?? [])
            .Where(item => item != null && DefaultItems.Any(known => known.Part == item.Part))
            .Concat(DefaultItems)
            .DistinctBy(item => item.Part)
            .Select(item =>
            {
                CardItem original = DefaultItems.First(known => known.Part == item.Part);

                foreach (CardDetail detail in Enum.GetValues<CardDetail>())
                    item = item.With(detail, (item.Get(detail) ?? original.Get(detail)) & GetAvailableInfo(item.Part, detail));

                return item;
            })
            .ToArray();
    }
}

/// <summary>
/// The parts that have a card.
/// </summary>
public enum HardwarePart
{
    /// <summary>The frames per second of a game.</summary>
    Frames,

    /// <summary>The processor.</summary>
    Processor,

    /// <summary>The graphics card.</summary>
    Graphics,

    /// <summary>The memory of the graphics card.</summary>
    VideoMemory,

    /// <summary>The RAM.</summary>
    Memory,

    /// <summary>The system drive.</summary>
    Storage,

    /// <summary>The network adapter.</summary>
    Network,

    /// <summary>The power used by the processor and the graphics card.</summary>
    Power
}

/// <summary>
/// How much a card shows.
/// </summary>
public enum CardDetail
{
    /// <summary>One line with the most important numbers.</summary>
    Compact,

    /// <summary>A large number with a bar.</summary>
    Standard,

    /// <summary>More numbers and a graph.</summary>
    Detailed
}

/// <summary>
/// How a card is labelled.
/// </summary>
public enum PartLabelStyle
{
    /// <summary>The name of the part, such as Graphics.</summary>
    Names,

    /// <summary>A small picture.</summary>
    Icons,

    /// <summary>The name of the device, such as RTX 3080.</summary>
    Devices
}

/// <summary>
/// How an amount of memory is written.
/// </summary>
public enum AmountFormat
{
    /// <summary>The used share, such as 57%.</summary>
    Percent,

    /// <summary>The used amount, such as 18.2 GB.</summary>
    Used,

    /// <summary>The used and the total amount, such as 18.2/31.9 GB.</summary>
    UsedAndTotal
}
