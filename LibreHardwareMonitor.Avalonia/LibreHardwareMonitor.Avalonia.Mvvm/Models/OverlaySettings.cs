// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Serialization;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Holds the preferences for the overlay.
/// </summary>
public sealed record OverlaySettings : CardSettings
{
    // The standard, the compact and the detailed choice of each part.
    private static readonly CardItem[] OriginalItems =
    [
        new(HardwarePart.Frames,
            CardInfo.Label | CardInfo.Frames | CardInfo.FrameTime | CardInfo.Graph,
            CardInfo.Label | CardInfo.Frames,
            CardInfo.Label | CardInfo.Frames | CardInfo.Average | CardInfo.Lowest | CardInfo.FrameTime | CardInfo.Graph),
        new(HardwarePart.Processor,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load | CardInfo.Graph,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load | CardInfo.Clock | CardInfo.Fan | CardInfo.Graph),
        new(HardwarePart.Graphics,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load | CardInfo.Graph,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Load | CardInfo.Clock | CardInfo.Fan | CardInfo.Graph),
        new(HardwarePart.VideoMemory,
            CardInfo.Label | CardInfo.Used | CardInfo.Temperature | CardInfo.Graph,
            CardInfo.Label | CardInfo.Used,
            CardInfo.Label | CardInfo.Used | CardInfo.Temperature | CardInfo.Share | CardInfo.Free | CardInfo.Graph),
        new(HardwarePart.Memory,
            CardInfo.Label | CardInfo.Used | CardInfo.Share | CardInfo.Graph,
            CardInfo.Label | CardInfo.Used,
            CardInfo.Label | CardInfo.Used | CardInfo.Apps | CardInfo.Graph),
        new(HardwarePart.Storage,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Used | CardInfo.Graph,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Used,
            CardInfo.Label | CardInfo.Temperature | CardInfo.Used | CardInfo.Read | CardInfo.Write | CardInfo.Graph),
        new(HardwarePart.Network,
            CardInfo.Label | CardInfo.Download | CardInfo.Upload | CardInfo.Graph,
            CardInfo.Label | CardInfo.Download | CardInfo.Upload,
            CardInfo.Label | CardInfo.Download | CardInfo.Upload | CardInfo.Peak | CardInfo.Graph),
        new(HardwarePart.Power,
            CardInfo.Label | CardInfo.Power | CardInfo.Graph,
            CardInfo.Label | CardInfo.Power,
            CardInfo.Label | CardInfo.Power | CardInfo.ProcessorPower | CardInfo.GraphicsPower | CardInfo.Peak | CardInfo.Graph)
    ];

    /// <summary>Gets whether the overlay opens when a game starts and closes when it ends.</summary>
    public bool OpenWithGame { get; init; } = true;

    /// <summary>Gets the keys that show or hide the overlay from anywhere.</summary>
    public OverlayShortcut Shortcut { get; init; } = OverlayShortcut.CtrlShiftO;

    /// <summary>Gets whether the frames per second are shown.</summary>
    public bool ShowFrames { get; init; } = true;

    /// <summary>Gets the display for the overlay. A null value selects the display with the game, or the main display without one.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OverlayDisplay Display { get; init; }

    /// <summary>Gets the place between the left and the right edge of the display in percent.</summary>
    public int HorizontalPosition { get; init; } = 50;

    /// <summary>Gets the place between the upper and the lower edge of the display in percent.</summary>
    public int VerticalPosition { get; init; }

    /// <inheritdoc/>
    public override CardSettings Normalize() => (OverlaySettings)base.Normalize() with
    {
        HorizontalPosition = Math.Clamp(HorizontalPosition, 0, 100),
        VerticalPosition = Math.Clamp(VerticalPosition, 0, 100)
    };

    /// <inheritdoc/>
    protected override IReadOnlyList<CardItem> DefaultItems => OriginalItems;

    /// <inheritdoc/>
    protected override CardInfo GetAvailableInfo(HardwarePart part, CardDetail detail)
    {
        CardInfo info = base.GetAvailableInfo(part, detail);

        // The compact overlay is a single line without a bar.
        return detail == CardDetail.Compact ? info & ~CardInfo.Graph : info;
    }

    /// <inheritdoc/>
    public override bool IsShown(HardwarePart part) => part switch
    {
        HardwarePart.Frames => ShowFrames,

        // The other detail levels only fit in one row without it.
        HardwarePart.Power => ShowPower ?? Detail == CardDetail.Standard,
        _ => base.IsShown(part)
    };

    /// <inheritdoc/>
    public override CardSettings WithPart(HardwarePart part, bool isShown) =>
        part == HardwarePart.Frames ? this with { ShowFrames = isShown } : base.WithPart(part, isShown);
}

/// <summary>
/// A connected display.
/// </summary>
/// <param name="Name">The name of the display. Two displays of the same model can share it.</param>
/// <param name="X">The left edge in screen pixels.</param>
/// <param name="Y">The upper edge in screen pixels.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
public sealed record OverlayDisplay(string Name, int X, int Y, int Width, int Height)
{
    /// <summary>
    /// Finds this display among the connected ones, even if it was moved or changed its resolution.
    /// </summary>
    /// <param name="displays">The connected displays.</param>
    /// <returns>The display. Returns null if it is not connected.</returns>
    public OverlayDisplay FindIn(IReadOnlyList<OverlayDisplay> displays)
    {
        OverlayDisplay[] sameName = displays.Where(display => display.Name == Name).ToArray();

        return sameName.FirstOrDefault(display => display.X == X && display.Y == Y) ?? (sameName.Length == 1 ? sameName[0] : null);
    }
}

/// <summary>
/// The keys that show or hide the overlay.
/// </summary>
public enum OverlayShortcut
{
    /// <summary>Ctrl, Shift and O.</summary>
    CtrlShiftO,

    /// <summary>Ctrl, Alt and O.</summary>
    CtrlAltO,

    /// <summary>No shortcut.</summary>
    Off
}
