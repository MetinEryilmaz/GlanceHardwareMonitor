// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using BlackSharp.Core.Converters;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Formatting;

/// <summary>
/// Formats readings for the dashboard. Uses fewer digits than the sensor tree.
/// </summary>
public static class DashboardFormatter
{
    /// <summary>
    /// The text for a reading that is not available.
    /// </summary>
    public const string Missing = "–";

    private const double Megabyte = 1024 * 1024;
    private const double Gigabyte = 1024 * Megabyte;

    /// <summary>
    /// Formats a temperature with its unit.
    /// </summary>
    /// <param name="celsius">The temperature in degrees Celsius.</param>
    /// <param name="unit">The unit to show.</param>
    /// <returns>The text.</returns>
    public static string Temperature(float? celsius, TemperatureUnit unit) => celsius == null ? Missing : TemperatureNumber(celsius, unit) + TemperatureSymbol(unit);

    /// <summary>
    /// Formats a temperature without its unit.
    /// </summary>
    /// <param name="celsius">The temperature in degrees Celsius.</param>
    /// <param name="unit">The unit to show.</param>
    /// <returns>The text.</returns>
    public static string TemperatureNumber(float? celsius, TemperatureUnit unit)
    {
        return celsius == null
            ? Missing
            : Text("{0:F0}", unit == TemperatureUnit.Fahrenheit ? TemperatureConverter.CelsiusToFahrenheit(celsius.Value) : celsius.Value);
    }

    /// <summary>
    /// Gets the symbol of a temperature unit.
    /// </summary>
    /// <param name="unit">The unit.</param>
    /// <returns>The symbol.</returns>
    public static string TemperatureSymbol(TemperatureUnit unit) => unit == TemperatureUnit.Fahrenheit ? "°F" : "°C";

    /// <summary>
    /// Formats a share in percent.
    /// </summary>
    /// <param name="percent">The value.</param>
    /// <returns>The text.</returns>
    public static string Percent(double? percent) => percent == null ? Missing : Text(LanguageResources.PercentFormat, percent.Value);

    /// <summary>
    /// Formats a clock in gigahertz.
    /// </summary>
    /// <param name="megahertz">The clock in megahertz.</param>
    /// <returns>The text.</returns>
    public static string Clock(double? megahertz) => megahertz == null ? Missing : Text("{0:F2} GHz", megahertz.Value / 1000);

    /// <summary>
    /// Formats a value with a fixed unit.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="format">The composite format including the unit.</param>
    /// <returns>The text.</returns>
    public static string Number(float? value, string format) => value == null ? Missing : Text(format, value.Value);

    /// <summary>
    /// Formats an amount of memory or drive space.
    /// </summary>
    /// <param name="bytes">The amount in bytes.</param>
    /// <returns>The text.</returns>
    public static string Size(double? bytes)
    {
        return bytes switch
        {
            null => Missing,
            >= 1000 * Gigabyte => Text("{0:F1} TB", bytes.Value / Gigabyte / 1024),
            >= 100 * Gigabyte => Text("{0:F0} GB", bytes.Value / Gigabyte),
            >= 0.0999 * Gigabyte => Text("{0:F1} GB", bytes.Value / Gigabyte),
            _ => Text("{0:F0} MB", bytes.Value / Megabyte)
        };
    }

    /// <summary>
    /// Formats a transfer speed.
    /// </summary>
    /// <param name="bytesPerSecond">The speed in bytes per second.</param>
    /// <returns>The text.</returns>
    public static string Speed(double? bytesPerSecond)
    {
        return bytesPerSecond switch
        {
            null => Missing,
            >= 0.0999 * Megabyte => Text("{0:F1} MB/s", bytesPerSecond.Value / Megabyte),
            _ => Text("{0:F0} KB/s", bytesPerSecond.Value / 1024)
        };
    }

    private static string Text(string format, double value) => string.Format(CultureInfo.CurrentCulture, format, value);
}
