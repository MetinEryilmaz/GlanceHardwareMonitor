// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Serialization;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// The things that a card can show. They appear in this order.
/// </summary>
[Flags]
public enum CardInfo
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>The name, the picture or the device.</summary>
    Label = 1 << 0,

    /// <summary>The frames per second.</summary>
    Frames = 1 << 1,

    /// <summary>The average frames per second.</summary>
    Average = 1 << 2,

    /// <summary>The lowest frames per second.</summary>
    Lowest = 1 << 3,

    /// <summary>The time for one frame.</summary>
    FrameTime = 1 << 4,

    /// <summary>The temperature.</summary>
    Temperature = 1 << 5,

    /// <summary>The temperature of the hottest point.</summary>
    HotSpot = 1 << 6,

    /// <summary>The load.</summary>
    Load = 1 << 7,

    /// <summary>The used amount of memory or space.</summary>
    Used = 1 << 8,

    /// <summary>The used amount of memory in another format.</summary>
    Share = 1 << 9,

    /// <summary>The free amount of memory.</summary>
    Free = 1 << 10,

    /// <summary>The clock.</summary>
    Clock = 1 << 11,

    /// <summary>The power.</summary>
    Power = 1 << 12,

    /// <summary>The speed of the fan.</summary>
    Fan = 1 << 13,

    /// <summary>The share of time in which a drive works.</summary>
    Busy = 1 << 14,

    /// <summary>The speed of reading.</summary>
    Read = 1 << 15,

    /// <summary>The speed of writing.</summary>
    Write = 1 << 16,

    /// <summary>The speed of downloads.</summary>
    Download = 1 << 17,

    /// <summary>The speed of uploads.</summary>
    Upload = 1 << 18,

    /// <summary>The share of the processor in the power.</summary>
    ProcessorPower = 1 << 19,

    /// <summary>The share of the graphics card in the power.</summary>
    GraphicsPower = 1 << 20,

    /// <summary>The highest value of the last minute.</summary>
    Peak = 1 << 21,

    /// <summary>The apps that use the most memory.</summary>
    Apps = 1 << 22,

    /// <summary>The bar, or the graph of the detailed card.</summary>
    Graph = 1 << 23
}

/// <summary>
/// A part and what its card shows. Each detail level has its own choice. A null value selects the original choice.
/// </summary>
/// <param name="Part">The part.</param>
/// <param name="Info">What the standard card and the taskbar show.</param>
/// <param name="CompactInfo">What the compact card shows.</param>
/// <param name="DetailedInfo">What the detailed card shows.</param>
public sealed record CardItem(HardwarePart Part,
    CardInfo? Info = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CardInfo? CompactInfo = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CardInfo? DetailedInfo = null)
{
    /// <summary>
    /// Gets what the card shows at a detail level.
    /// </summary>
    /// <param name="detail">The detail level.</param>
    /// <returns>The choice.</returns>
    public CardInfo? Get(CardDetail detail) => detail switch
    {
        CardDetail.Compact => CompactInfo,
        CardDetail.Detailed => DetailedInfo,
        _ => Info
    };

    /// <summary>
    /// Changes what the card shows at a detail level.
    /// </summary>
    /// <param name="detail">The detail level.</param>
    /// <param name="info">The new choice.</param>
    /// <returns>The changed item.</returns>
    public CardItem With(CardDetail detail, CardInfo? info) => detail switch
    {
        CardDetail.Compact => this with { CompactInfo = info },
        CardDetail.Detailed => this with { DetailedInfo = info },
        _ => this with { Info = info }
    };
}
