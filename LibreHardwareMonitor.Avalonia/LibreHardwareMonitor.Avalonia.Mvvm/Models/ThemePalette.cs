// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// The colours that a theme gives to readings and apps, as hexadecimal values. DashboardColors.axaml has the colours of everything else.
/// </summary>
public sealed record ThemePalette
{
    private static readonly ThemePalette Modern = new()
    {
        Frames = "#F5E07A",
        Processor = "#74B9FF",
        Graphics = "#A5D86A",
        Memory = "#C3B1FF",
        Storage = "#F29CC3",
        Network = "#4FD1C5",
        Power = "#D5DADF",
        Text = "#F1F3F5",
        Hot = "#FFAA66",
        CardBackground = "#0B0D0E",
        CardTint = 0.13,
        VideoMemoryTint = 0.24,
        Windows = "#9DB4C8",
        OtherApps = "#5F6A75",
        Shared = "#7F8993",
        Apps = ["#74B9FF", "#C3B1FF", "#7FD6C2", "#5F8FD9", "#F29CC3", "#F2D06B", "#A5D86A", "#4FD1C5", "#E3A6F0", "#7E9CC0", "#8CA4FF", "#C9B79C", "#6FBF8B"]
    };

    // The colours come from the graph of the Windows Forms application. Its red marks hot parts here.
    private static readonly ThemePalette ClassicDark = new()
    {
        Frames = "#E9E9E9",
        Processor = "#82AAFF",
        Graphics = "#C3E88D",
        Memory = "#C792EA",
        Storage = "#FFCB6B",
        Network = "#73D1C8",
        Power = "#BDBDBD",
        Text = "#E9E9E9",
        Hot = "#FF8794",
        CardBackground = "#1E1E1E",
        CardTint = 0.07,
        VideoMemoryTint = 0.12,
        Windows = "#9E9E9E",
        OtherApps = "#5D5D5D",
        Shared = "#7A7A7A",
        Apps = ["#82AAFF", "#C792EA", "#73D1C8", "#7986CB", "#F78C6A", "#FFCB6B", "#C3E88D", "#009688", "#89DDF3", "#FFE082", "#B39DDB", "#A1B56C", "#C9A98C"]
    };

    // The same graph in the black theme. Its blue is lighter here, because it also colours text.
    private static readonly ThemePalette ClassicBlack = new()
    {
        Frames = "#FFFFFF",
        Processor = "#00E1FD",
        Graphics = "#00FF5B",
        Memory = "#FF2CDF",
        Storage = "#FFE53B",
        Network = "#7B78FF",
        Power = "#B4B4B4",
        Text = "#DADADA",
        Hot = "#FF5C5C",
        CardBackground = "#000000",
        CardTint = 0.07,
        VideoMemoryTint = 0.12,
        Windows = "#A0A0A0",
        OtherApps = "#494949",
        Shared = "#6E6E6E",
        Apps = ["#00E1FD", "#FF2CDF", "#00FF5B", "#4A45FF", "#FF0A6C", "#FFE53B", "#0A8C99", "#B47CFF", "#9DFF00", "#008CFF", "#FF9DF2", "#00B36B", "#C9B200"]
    };

    /// <summary>Gets the colours of the current theme.</summary>
    public static ThemePalette Current { get; internal set; } = Modern;

    /// <summary>Gets the colour of the frames per second.</summary>
    public string Frames { get; private init; }

    /// <summary>Gets the colour of the processor.</summary>
    public string Processor { get; private init; }

    /// <summary>Gets the colour of the graphics card and its memory.</summary>
    public string Graphics { get; private init; }

    /// <summary>Gets the colour of the RAM.</summary>
    public string Memory { get; private init; }

    /// <summary>Gets the colour of the drives.</summary>
    public string Storage { get; private init; }

    /// <summary>Gets the colour of the network.</summary>
    public string Network { get; private init; }

    /// <summary>Gets the colour of the power.</summary>
    public string Power { get; private init; }

    /// <summary>Gets the colour of readings beside a coloured label.</summary>
    public string Text { get; private init; }

    /// <summary>Gets the colour of a temperature at or above its limit.</summary>
    public string Hot { get; private init; }

    /// <summary>Gets the background of the cards in the overlay and the widgets.</summary>
    public string CardBackground { get; private init; }

    /// <summary>Gets how much of the part's colour the background of its card has, from 0 to 1.</summary>
    public double CardTint { get; private init; }

    /// <summary>Gets the same for the memory of the graphics card. A stronger tone keeps it apart from the graphics card next to it.</summary>
    public double VideoMemoryTint { get; private init; }

    /// <summary>Gets the colour of Windows in the app breakdown.</summary>
    public string Windows { get; private init; }

    /// <summary>Gets the colour of all small apps together.</summary>
    public string OtherApps { get; private init; }

    /// <summary>Gets the colour of shared memory.</summary>
    public string Shared { get; private init; }

    /// <summary>Gets the colours of the other apps. None of them looks like <see cref="Hot"/>. Every theme has the same number.</summary>
    public IReadOnlyList<string> Apps { get; private init; }

    /// <summary>
    /// Gets the colour of a part.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <returns>The colour.</returns>
    public string GetColor(HardwarePart part) => part switch
    {
        HardwarePart.Frames => Frames,
        HardwarePart.Processor => Processor,
        HardwarePart.Graphics or HardwarePart.VideoMemory => Graphics,
        HardwarePart.Memory => Memory,
        HardwarePart.Storage => Storage,
        HardwarePart.Network => Network,
        _ => Power
    };

    /// <summary>
    /// Gets the colours of a theme.
    /// </summary>
    /// <param name="theme">The theme.</param>
    /// <returns>The colours. The light theme has the ones of the dark theme, because the cards also lie on top of games and pictures.</returns>
    public static ThemePalette Get(AppTheme theme) => theme switch
    {
        AppTheme.ClassicDark => ClassicDark,
        AppTheme.ClassicBlack => ClassicBlack,
        _ => Modern
    };
}
