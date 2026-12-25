// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Serialization;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// A temperature with its colour. Temperatures in between get a mix of their neighbours.
/// </summary>
/// <param name="Temperature">The temperature in degrees Celsius.</param>
/// <param name="Color">The colour as a hexadecimal value.</param>
public sealed record HeatStop(int Temperature, string Color);

/// <summary>
/// Ready-made colours for temperatures.
/// </summary>
public enum HeatGradient
{
    /// <summary>Blue, green, yellow, orange and red.</summary>
    BlueToRed,

    /// <summary>Green, yellow and red like a traffic light.</summary>
    GreenToRed,

    /// <summary>White, yellow, orange and red like glowing metal.</summary>
    WhiteToRed,

    /// <summary>Bright blue, violet and pink.</summary>
    Neon
}

/// <summary>
/// Holds how the colour of a temperature shows its heat.
/// </summary>
public sealed record HeatStyle
{
    /// <summary>The original colours.</summary>
    public static readonly HeatStyle Original = new();

    /// <summary>The highest temperature that can have its own colour.</summary>
    public const int MaximumTemperature = 110;

    /// <summary>The largest number of degrees with the same colour.</summary>
    public const int MaximumStep = 25;

    /// <summary>The smallest number of colours.</summary>
    public const int MinimumStops = 2;

    /// <summary>The largest number of colours.</summary>
    public const int MaximumStops = 8;

    /// <summary>Gets whether the colour of a temperature shows its heat.</summary>
    public bool IsOn { get; init; } = true;

    /// <summary>Gets after how many degrees the colour changes.</summary>
    public int Step { get; init; } = 5;

    /// <summary>Gets the colours that the user chose. A null value selects the original ones.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<HeatStop> Stops { get; init; }

    /// <summary>
    /// Gets the colours of a ready-made gradient.
    /// </summary>
    /// <param name="gradient">The gradient.</param>
    /// <returns>The colours in the order of their temperatures.</returns>
    public static IReadOnlyList<HeatStop> GetStops(HeatGradient gradient) => gradient switch
    {
        HeatGradient.BlueToRed => [new(30, "#5CB8FF"), new(50, "#4FE08A"), new(65, "#FFE04D"), new(80, "#FF9A3D"), new(90, "#FF4A4A")],
        HeatGradient.GreenToRed => [new(50, "#5FE07A"), new(70, "#FFD94A"), new(85, "#FF4A4A")],
        HeatGradient.WhiteToRed => [new(40, "#FFFFFF"), new(60, "#FFE27A"), new(75, "#FF9A3D"), new(90, "#FF4A3A")],
        _ => [new(35, "#3DF2FF"), new(60, "#7B8CFF"), new(75, "#D15CFF"), new(90, "#FF3D9A")]
    };

    /// <summary>
    /// Gets the colours in use.
    /// </summary>
    /// <returns>The colours in the order of the user.</returns>
    public IReadOnlyList<HeatStop> GetStops() => Stops ?? GetStops(HeatGradient.BlueToRed);

    /// <summary>
    /// Finds the colour of a temperature.
    /// </summary>
    /// <param name="temperature">The temperature in degrees Celsius.</param>
    /// <returns>The colour as a hexadecimal value.</returns>
    public string GetColor(double temperature)
    {
        // The colour belongs to the number on the screen, which has no decimals.
        temperature = Math.Round(temperature);

        if (Step > 1)
            temperature = Math.Floor(temperature / Step) * Step;

        HeatStop lower = null;

        foreach (HeatStop stop in GetStops().OrderBy(stop => stop.Temperature))
        {
            if (stop.Temperature > temperature)
            {
                return lower == null
                    ? stop.Color
                    : HexColor.Blend(lower.Color, stop.Color, (temperature - lower.Temperature) / (stop.Temperature - lower.Temperature));
            }

            lower = stop;
        }

        return lower?.Color;
    }

    /// <summary>
    /// Leaves out values from a settings file that cannot be used.
    /// </summary>
    /// <returns>The usable colours.</returns>
    public HeatStyle Normalize()
    {
        HeatStop[] stops = Stops?
            .Select(stop => stop == null ? null : new HeatStop(Math.Clamp(stop.Temperature, 0, MaximumTemperature), HexColor.Normalize(stop.Color)))
            .Where(stop => stop?.Color != null)
            .OrderBy(stop => stop.Temperature)
            .Take(MaximumStops)
            .ToArray();

        return this with { Step = Math.Clamp(Step, 1, MaximumStep), Stops = stops?.Length >= MinimumStops ? stops : null };
    }
}
