// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Serialization;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Holds the preferences for the taskbar display.
/// </summary>
public sealed record TaskbarSettings : CardSettings
{
    /// <summary>
    /// The largest distance from the left edge in pixels.
    /// </summary>
    public const int MaximumOffset = 1000;

    /// <summary>
    /// The smallest distance between two columns in pixels.
    /// </summary>
    public const int MinimumSpacing = 4;

    /// <summary>
    /// The largest distance between two columns in pixels.
    /// </summary>
    public const int MaximumSpacing = 80;

    // Two parts share a column, so the related ones follow each other.
    private static readonly CardItem[] OriginalItems =
    [
        new(HardwarePart.Processor, CardInfo.Label | CardInfo.Temperature | CardInfo.Load),
        new(HardwarePart.Graphics, CardInfo.Label | CardInfo.Temperature | CardInfo.Load),
        new(HardwarePart.Memory, CardInfo.Label | CardInfo.Used),
        new(HardwarePart.VideoMemory, CardInfo.Label | CardInfo.Temperature | CardInfo.Used),
        new(HardwarePart.Network, CardInfo.Label | CardInfo.Download | CardInfo.Upload),
        new(HardwarePart.Storage, CardInfo.Label | CardInfo.Temperature | CardInfo.Used),
        new(HardwarePart.Power, CardInfo.Label | CardInfo.Power)
    ];

    /// <summary>
    /// Creates the original preferences. They only show the most important numbers, because the space on the taskbar is small.
    /// </summary>
    public TaskbarSettings()
    {
        VideoMemoryFormat = AmountFormat.Percent;
        ShowStorage = false;
        ShowNetwork = false;
    }

    /// <summary>Gets whether the taskbar display is shown. It opens again when the application starts.</summary>
    public bool IsOpen { get; init; }

    /// <summary>Gets the display with the taskbar. A null value selects the main display.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OverlayDisplay Display { get; init; }

    /// <summary>Gets the distance from the left edge in pixels. It leaves room for the widgets button of Windows.</summary>
    public int Offset { get; init; }

    /// <summary>Gets the distance between two columns in pixels at the original size.</summary>
    public int Spacing { get; init; } = 12;

    /// <inheritdoc/>
    protected override IReadOnlyList<CardItem> DefaultItems => OriginalItems;

    /// <inheritdoc/>
    protected override CardInfo GetAvailableInfo(HardwarePart part, CardDetail detail) =>
        base.GetAvailableInfo(part, detail) & ~(CardInfo.Graph | CardInfo.Share | CardInfo.Peak | CardInfo.Apps);

    /// <inheritdoc/>
    public override CardSettings Normalize()
    {
        TaskbarSettings settings = (TaskbarSettings)base.Normalize();

        return settings with
        {
            // The taskbar has only one detail level.
            Detail = CardDetail.Standard,
            Items = settings.Items.Select(item => new CardItem(item.Part, item.Info)).ToArray(),
            Offset = Math.Clamp(Offset, 0, MaximumOffset),
            Spacing = Math.Clamp(Spacing, MinimumSpacing, MaximumSpacing)
        };
    }
}
