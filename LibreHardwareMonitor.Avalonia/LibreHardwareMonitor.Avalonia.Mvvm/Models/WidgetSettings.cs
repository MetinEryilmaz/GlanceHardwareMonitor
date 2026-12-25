// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Serialization;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Holds the preferences for the widgets.
/// </summary>
public sealed record WidgetSettings : CardSettings
{
    // The standard, the compact and the detailed choice of each part.
    private static readonly CardItem[] OriginalItems =
    [
        new(HardwarePart.Processor,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load | CardInfo.Graph,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load | CardInfo.Graph,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load | CardInfo.Clock | CardInfo.Power | CardInfo.Fan | CardInfo.Graph),
        new(HardwarePart.Memory,
            CardInfo.Label | CardInfo.Used | CardInfo.Share | CardInfo.Graph,
            CardInfo.Label | CardInfo.Used | CardInfo.Graph,
            CardInfo.Label | CardInfo.Used | CardInfo.Share | CardInfo.Apps | CardInfo.Graph),
        new(HardwarePart.Graphics,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load | CardInfo.Graph,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load | CardInfo.Graph,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load | CardInfo.Clock | CardInfo.Power | CardInfo.Fan | CardInfo.Graph),
        new(HardwarePart.VideoMemory,
            CardInfo.Label | CardInfo.Used | CardInfo.Temperature | CardInfo.Graph,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Used | CardInfo.Graph,
            CardInfo.Label | CardInfo.Used | CardInfo.Temperature | CardInfo.Share | CardInfo.Clock | CardInfo.Free | CardInfo.Graph),
        new(HardwarePart.Storage,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Used | CardInfo.Graph,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Used | CardInfo.Graph,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Used | CardInfo.Busy | CardInfo.Read | CardInfo.Write | CardInfo.Graph),
        new(HardwarePart.Network,
            CardInfo.Label | CardInfo.Download | CardInfo.Upload | CardInfo.Graph,
            CardInfo.Label | CardInfo.Download | CardInfo.Graph,
            CardInfo.Label | CardInfo.Download | CardInfo.Upload | CardInfo.Peak | CardInfo.Graph),
        new(HardwarePart.Power,
            CardInfo.Label | CardInfo.Power | CardInfo.Graph,
            CardInfo.Label | CardInfo.Power | CardInfo.Graph,
            CardInfo.Label | CardInfo.Power | CardInfo.ProcessorPower | CardInfo.GraphicsPower | CardInfo.Peak | CardInfo.Graph)
    ];

    /// <summary>Gets whether the widgets are on the desktop. They open again when the application starts.</summary>
    public bool IsOpen { get; init; }

    /// <summary>Gets whether the widgets stay above other windows instead of behind them.</summary>
    public bool KeepAbove { get; init; }

    /// <summary>Gets where the user put the widgets. A null value selects the upper right corner of the main screen.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WidgetPosition Position { get; init; }

    /// <inheritdoc/>
    protected override IReadOnlyList<CardItem> DefaultItems => OriginalItems;
}

/// <summary>
/// The place of one corner of the widgets in screen pixels. The corner stays in place when the widgets change their size.
/// </summary>
/// <param name="X">The horizontal place of the corner.</param>
/// <param name="Y">The vertical place of the corner.</param>
/// <param name="FromRight">Whether it is a right corner.</param>
/// <param name="FromBottom">Whether it is a lower corner.</param>
public sealed record WidgetPosition(int X, int Y, bool FromRight, bool FromBottom);
