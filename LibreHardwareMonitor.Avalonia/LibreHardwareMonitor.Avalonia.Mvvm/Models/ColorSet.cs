// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Colours for all parts that go together.
/// </summary>
public enum ColorSet
{
    /// <summary>The colours of the theme.</summary>
    Theme,

    /// <summary>Strong colours.</summary>
    Vivid,

    /// <summary>Pale colours.</summary>
    Pastel,

    /// <summary>Blue and green tones.</summary>
    Ocean,

    /// <summary>Yellow, pink and violet tones.</summary>
    Sunset,

    /// <summary>The colour of the processor for everything.</summary>
    OneColor
}

/// <summary>
/// Provides the colours of the sets.
/// </summary>
internal static class ColorSets
{
    // In the order of the parts. None of the colours looks like the ones for hot parts.
    private static readonly string[] Vivid = ["#FFE94A", "#2F9BFF", "#5BE02F", "#B6F03C", "#B05CFF", "#FF4FA0", "#14E0C8", "#FFFFFF"];
    private static readonly string[] Pastel = ["#FFF2B8", "#B5D8FF", "#CDEBB0", "#DDF2C4", "#DCCBFF", "#FFCCE3", "#B8EFE6", "#E6E9EC"];
    private static readonly string[] Ocean = ["#E8FBFF", "#4FC3FF", "#2EE6C5", "#8CF2DC", "#8AA9FF", "#5C8DFF", "#37D6E8", "#BFD9E8"];
    private static readonly string[] Sunset = ["#FFE7A0", "#FF7FB0", "#FFCF5C", "#FFE29A", "#C792FF", "#F26DD0", "#8FA8FF", "#F3E3DA"];

    /// <summary>
    /// Gives all parts the colours of a set.
    /// </summary>
    /// <param name="style">The current style.</param>
    /// <param name="set">The set.</param>
    /// <returns>The changed style.</returns>
    public static CardStyle Apply(CardStyle style, ColorSet set) => set == ColorSet.Theme
        ? style with { Colors = CardStyle.Original.Colors, TextColor = null, HotColor = null, BackgroundColor = null }
        : style with { Colors = GetColors(style, set) };

    /// <summary>
    /// Checks whether all parts have the colours of a set.
    /// </summary>
    /// <param name="style">The current style.</param>
    /// <param name="set">The set.</param>
    /// <returns>Whether the set is in use.</returns>
    public static bool IsUsed(CardStyle style, ColorSet set)
    {
        if (set == ColorSet.Theme)
            return style.HasOriginalColors;

        Dictionary<HardwarePart, string> colors = GetColors(style, set);

        return colors.Count == style.Colors.Count && colors.All(item => style.Colors.TryGetValue(item.Key, out string color) && color == item.Value);
    }

    private static Dictionary<HardwarePart, string> GetColors(CardStyle style, ColorSet set)
    {
        string[] colors = set switch
        {
            ColorSet.Vivid => Vivid,
            ColorSet.Pastel => Pastel,
            ColorSet.Ocean => Ocean,
            ColorSet.Sunset => Sunset,
            _ => null
        };

        return Enum.GetValues<HardwarePart>().ToDictionary(part => part, part => colors?[(int)part] ?? style.GetColor(HardwarePart.Processor));
    }
}
