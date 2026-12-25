// SPDX-License-Identifier: MPL-2.0

using System.Globalization;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// Reads and writes colours as hexadecimal values such as #74B9FF.
/// </summary>
internal static class HexColor
{
    /// <summary>
    /// Checks a written colour.
    /// </summary>
    /// <param name="text">The text, with or without the number sign.</param>
    /// <returns>The colour in capital letters. Returns null if the text is no colour with six digits.</returns>
    public static string Normalize(string text)
    {
        string digits = text?.Trim().TrimStart('#');

        return digits?.Length == 6 && digits.All(char.IsAsciiHexDigit) ? "#" + digits.ToUpperInvariant() : null;
    }

    /// <summary>
    /// Mixes two colours.
    /// </summary>
    /// <param name="background">The first colour.</param>
    /// <param name="color">The second colour.</param>
    /// <param name="share">The share of the second colour from 0 to 1.</param>
    /// <param name="transparency">The transparency in percent.</param>
    /// <returns>The mixed colour with its opacity.</returns>
    public static string Mix(string background, string color, double share, int transparency)
    {
        // A trace of background always stays, because Windows drops fully transparent areas.
        int opacity = Math.Max(1, (int)Math.Round((100 - transparency) * 2.55));

        return string.Create(CultureInfo.InvariantCulture, $"#{opacity:X2}{Blend(background, color, share).AsSpan(1)}");
    }

    /// <summary>
    /// Finds a colour between two others.
    /// </summary>
    /// <param name="first">The first colour.</param>
    /// <param name="second">The second colour.</param>
    /// <param name="share">The share of the second colour from 0 to 1.</param>
    /// <returns>The colour in between.</returns>
    public static string Blend(string first, string second, double share)
    {
        (int red, int green, int blue) = Split(first);
        (int otherRed, int otherGreen, int otherBlue) = Split(second);

        int Channel(int from, int to) => (int)Math.Round(from + (to - from) * share);

        return string.Create(CultureInfo.InvariantCulture, $"#{Channel(red, otherRed):X2}{Channel(green, otherGreen):X2}{Channel(blue, otherBlue):X2}");
    }

    /// <summary>
    /// Takes a colour apart.
    /// </summary>
    /// <param name="color">The colour.</param>
    /// <returns>The hue from 0 to 360, and the saturation and the brightness from 0 to 100.</returns>
    public static (double Hue, double Saturation, double Brightness) ToHsv(string color)
    {
        (int red, int green, int blue) = Split(color);

        double highest = Math.Max(red, Math.Max(green, blue));
        double range = highest - Math.Min(red, Math.Min(green, blue));
        double hue = 0;

        if (range > 0)
        {
            hue = highest == red ? (green - blue) / range
                : highest == green ? 2 + (blue - red) / range
                : 4 + (red - green) / range;

            hue = (hue * 60 + 360) % 360;
        }

        return (hue, highest == 0 ? 0 : range / highest * 100, highest / 2.55);
    }

    /// <summary>
    /// Puts a colour together.
    /// </summary>
    /// <param name="hue">The hue from 0 to 360.</param>
    /// <param name="saturation">The saturation from 0 to 100.</param>
    /// <param name="brightness">The brightness from 0 to 100.</param>
    /// <returns>The colour.</returns>
    public static string FromHsv(double hue, double saturation, double brightness)
    {
        int Channel(int offset)
        {
            double position = (offset + hue / 60) % 6;
            double share = Math.Clamp(Math.Min(position, 4 - position), 0, 1);

            return (int)Math.Round(brightness * 2.55 * (1 - saturation / 100 * share));
        }

        return string.Create(CultureInfo.InvariantCulture, $"#{Channel(5):X2}{Channel(3):X2}{Channel(1):X2}");
    }

    private static (int Red, int Green, int Blue) Split(string color)
    {
        int value = int.Parse(color.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        return ((value >> 16) & 0xFF, (value >> 8) & 0xFF, value & 0xFF);
    }
}
