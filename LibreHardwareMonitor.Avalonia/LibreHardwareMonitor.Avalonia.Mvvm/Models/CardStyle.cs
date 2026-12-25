// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Serialization;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Holds the colours and the text style of the overlay, the widgets or the taskbar display. Each has its own.
/// A missing colour comes from the theme.
/// </summary>
public sealed record CardStyle
{
    /// <summary>The colours and the text style of the theme.</summary>
    public static readonly CardStyle Original = new();

    /// <summary>Gets the colours that the user chose for parts, as hexadecimal values.</summary>
    public IReadOnlyDictionary<HardwarePart, string> Colors { get; init; } = new Dictionary<HardwarePart, string>();

    /// <summary>Gets the colour of the readings.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string TextColor { get; init; }

    /// <summary>Gets the colour of a temperature at or above its limit.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string HotColor { get; init; }

    /// <summary>Gets the colour of the background.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string BackgroundColor { get; init; }

    /// <summary>Gets whether the readings have the colour of their part.</summary>
    public bool HasColoredNumbers { get; init; }

    /// <summary>Gets how the colour of a temperature shows its heat.</summary>
    public HeatStyle Heat { get; init; } = HeatStyle.Original;

    /// <summary>Gets the name of the font. An empty name selects the original font.</summary>
    public string FontFamily { get; init; } = string.Empty;

    /// <summary>Gets the thickness of the text.</summary>
    public TextThickness Thickness { get; init; } = TextThickness.Original;

    /// <summary>Gets what separates the text from its background.</summary>
    public TextEdge Edge { get; init; } = TextEdge.None;

    /// <summary>Gets how the edges of the letters are drawn.</summary>
    public TextSmoothing Smoothing { get; init; } = TextSmoothing.Automatic;

    /// <summary>Gets whether all colours come from the theme.</summary>
    [JsonIgnore]
    public bool HasOriginalColors => Colors.Count == 0 && TextColor == null && HotColor == null && BackgroundColor == null;

    /// <summary>
    /// Gets the colour of a part.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <returns>The colour as a hexadecimal value.</returns>
    public string GetColor(HardwarePart part) => Colors.TryGetValue(part, out string color) ? color : ThemePalette.Current.GetColor(part);

    /// <summary>
    /// Gets the colour of the readings of a part.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <param name="hasLabel">Whether the part has a label. Without one the colour still tells the part.</param>
    /// <returns>The colour as a hexadecimal value.</returns>
    public string GetNumberColor(HardwarePart part, bool hasLabel) => hasLabel && !HasColoredNumbers ? GetTextColor() : GetColor(part);

    /// <summary>
    /// Gets the colour of the readings beside a coloured label.
    /// </summary>
    /// <returns>The colour as a hexadecimal value.</returns>
    public string GetTextColor() => TextColor ?? ThemePalette.Current.Text;

    /// <summary>
    /// Gets the colour of a temperature at or above its limit.
    /// </summary>
    /// <returns>The colour as a hexadecimal value.</returns>
    public string GetHotColor() => HotColor ?? ThemePalette.Current.Hot;

    /// <summary>
    /// Gets the colour of the background.
    /// </summary>
    /// <returns>The colour as a hexadecimal value.</returns>
    public string GetBackgroundColor() => BackgroundColor ?? ThemePalette.Current.CardBackground;

    /// <summary>
    /// Changes the colour of a part.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <param name="color">The new colour. A null value selects the one of the theme.</param>
    /// <returns>The changed style.</returns>
    public CardStyle WithColor(HardwarePart part, string color)
    {
        Dictionary<HardwarePart, string> colors = new(Colors);

        if (color == null)
            colors.Remove(part);
        else
            colors[part] = color;

        return this with { Colors = colors };
    }

    /// <summary>
    /// Leaves out values from a settings file that cannot be used.
    /// </summary>
    /// <returns>The usable style.</returns>
    public CardStyle Normalize() => this with
    {
        Colors = (Colors ?? new Dictionary<HardwarePart, string>())
            .Select(item => (item.Key, Color: HexColor.Normalize(item.Value)))
            .Where(item => item.Color != null)
            .ToDictionary(item => item.Key, item => item.Color),
        TextColor = HexColor.Normalize(TextColor),
        HotColor = HexColor.Normalize(HotColor),
        BackgroundColor = HexColor.Normalize(BackgroundColor),
        Heat = (Heat ?? HeatStyle.Original).Normalize(),
        FontFamily = IsUsableFont(FontFamily) ? FontFamily.Trim() : string.Empty
    };

    /// <summary>
    /// Checks the name of a font. Some characters would make a list or an address out of it.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether the name stands for one font.</returns>
    public static bool IsUsableFont(string name) => !string.IsNullOrWhiteSpace(name) && name.IndexOfAny([',', '#', ':', '/']) < 0;
}

/// <summary>
/// The thickness of the text on cards.
/// </summary>
public enum TextThickness
{
    /// <summary>Thin letters.</summary>
    Light,

    /// <summary>Normal letters with stronger labels and large numbers.</summary>
    Original,

    /// <summary>Thick letters.</summary>
    Bold
}

/// <summary>
/// What separates the text on cards from its background.
/// </summary>
public enum TextEdge
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>A soft shadow below the letters.</summary>
    Shadow,

    /// <summary>A dark edge around the letters.</summary>
    Dark
}

/// <summary>
/// How the edges of letters are drawn.
/// </summary>
public enum TextSmoothing
{
    /// <summary>The application decides.</summary>
    Automatic,

    /// <summary>Soft edges that keep the exact shape of the letters.</summary>
    Smooth,

    /// <summary>Edges that are moved to whole pixels.</summary>
    Sharp,

    /// <summary>Hard edges without smoothing.</summary>
    Pixels
}
