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

    /// <summary>
    /// The largest radius of the corners in pixels.
    /// </summary>
    public const int MaximumCornerRadius = 12;

    /// <summary>
    /// The largest distance from the middle of the taskbar in pixels.
    /// </summary>
    public const int MaximumVerticalOffset = 16;

    /// <summary>
    /// The largest space between the numbers and the left or right edge of the background in pixels.
    /// </summary>
    public const int MaximumBackgroundWidth = 40;

    /// <summary>
    /// The largest space between the numbers and the upper or lower edge of the background in pixels.
    /// </summary>
    public const int MaximumBackgroundHeight = 16;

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

    /// <summary>Gets the number of rows.</summary>
    public TaskbarRows Rows { get; init; } = TaskbarRows.Two;

    /// <summary>Gets what the small graphs show.</summary>
    public TaskbarGraph Graph { get; init; } = TaskbarGraph.Bar;

    /// <summary>Gets how far the numbers are above the middle of the taskbar in pixels. Negative values are below it.</summary>
    public int VerticalOffset { get; init; }

    /// <summary>Gets whether thin vertical lines separate the columns.</summary>
    public bool HasSeparators { get; init; }

    /// <summary>Gets whether a thin horizontal line separates the rows.</summary>
    public bool HasRowSeparator { get; init; }

    /// <summary>Gets when the numbers have a background.</summary>
    public TaskbarBackground Background { get; init; } = TaskbarBackground.Automatic;

    /// <summary>Gets the space between the numbers and the left edge of the background in pixels at the original size.</summary>
    public int BackgroundLeft { get; init; } = 8;

    /// <summary>Gets the space between the numbers and the right edge of the background in pixels at the original size.</summary>
    public int BackgroundRight { get; init; } = 8;

    /// <summary>Gets the additional space between the numbers and the upper edge of the background in pixels at the original size.</summary>
    public int BackgroundTop { get; init; }

    /// <summary>Gets the additional space between the numbers and the lower edge of the background in pixels at the original size.</summary>
    public int BackgroundBottom { get; init; }

    /// <summary>Gets the radius of the corners of the background in pixels at the original size.</summary>
    public int CornerRadius { get; init; } = 4;

    /// <inheritdoc/>
    protected override IReadOnlyList<CardItem> DefaultItems => OriginalItems;

    /// <inheritdoc/>
    protected override CardInfo GetAvailableInfo(HardwarePart part, CardDetail detail) =>
        base.GetAvailableInfo(part, detail) & ~(CardInfo.Share | CardInfo.Peak | CardInfo.Apps);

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
            Spacing = Math.Clamp(Spacing, MinimumSpacing, MaximumSpacing),
            VerticalOffset = Math.Clamp(VerticalOffset, -MaximumVerticalOffset, MaximumVerticalOffset),
            BackgroundLeft = Math.Clamp(BackgroundLeft, 0, MaximumBackgroundWidth),
            BackgroundRight = Math.Clamp(BackgroundRight, 0, MaximumBackgroundWidth),
            BackgroundTop = Math.Clamp(BackgroundTop, 0, MaximumBackgroundHeight),
            BackgroundBottom = Math.Clamp(BackgroundBottom, 0, MaximumBackgroundHeight),
            CornerRadius = Math.Clamp(CornerRadius, 0, MaximumCornerRadius)
        };
    }
}

/// <summary>
/// The number of rows of the taskbar display.
/// </summary>
public enum TaskbarRows
{
    /// <summary>All parts side by side.</summary>
    One,

    /// <summary>Two parts on top of each other.</summary>
    Two
}

/// <summary>
/// What the small graphs of the taskbar display show.
/// </summary>
public enum TaskbarGraph
{
    /// <summary>The current value as a bar.</summary>
    Bar,

    /// <summary>The last minute.</summary>
    History
}

/// <summary>
/// When the taskbar display has a background.
/// </summary>
public enum TaskbarBackground
{
    /// <summary>Only on a light taskbar, where the numbers would be hard to read.</summary>
    Automatic,

    /// <summary>Never.</summary>
    None,

    /// <summary>Always.</summary>
    Solid
}
