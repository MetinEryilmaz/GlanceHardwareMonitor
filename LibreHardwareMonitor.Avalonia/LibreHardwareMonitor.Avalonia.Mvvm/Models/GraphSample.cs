// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// One point of the graph on a processor or graphics card.
/// </summary>
/// <param name="Time">The time of the reading.</param>
/// <param name="Load">The load in percent. A null value indicates that it could not be read.</param>
/// <param name="Temperature">The temperature in degrees Celsius. A null value indicates that it could not be read.</param>
public readonly record struct GraphSample(DateTime Time, float? Load, float? Temperature);

/// <summary>
/// One part of a stacked bar.
/// </summary>
/// <param name="Fraction">The share of the whole bar from 0 to 1.</param>
/// <param name="HatchedFraction">The share of the whole bar that is drawn hatched, at the end of this part.</param>
/// <param name="Color">The colour as a hexadecimal value.</param>
public readonly record struct StackedBarSegment(double Fraction, double HatchedFraction, string Color);

/// <summary>
/// The pages of the main window.
/// </summary>
public enum AppPage
{
    /// <summary>The most important readings at a glance.</summary>
    Dashboard,

    /// <summary>What every running app uses.</summary>
    Apps,

    /// <summary>The complete sensor tree.</summary>
    Sensors,

    /// <summary>The settings of the overlay.</summary>
    Overlay,

    /// <summary>The preview and the settings of the widgets.</summary>
    Widgets,

    /// <summary>The preview and the settings of the taskbar display.</summary>
    Taskbar,

    /// <summary>The choice of a theme.</summary>
    Themes
}

/// <summary>
/// How a temperature compares with the limits of its part.
/// </summary>
public enum TemperatureLevel
{
    /// <summary>There is no reading.</summary>
    Unknown,

    /// <summary>Below both limits.</summary>
    Cool,

    /// <summary>Higher than usual, but still fine.</summary>
    Warm,

    /// <summary>At or above the hot limit.</summary>
    Hot
}
