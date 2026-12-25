// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// The most important readings of each part. A null reading indicates that it could not be read, a null part that the PC has none.
/// Temperatures are in degrees Celsius, shares in percent, clocks in megahertz, sizes in bytes and speeds in bytes per second.
/// </summary>
/// <param name="Time">The time of the readings.</param>
/// <param name="Processor">The processor.</param>
/// <param name="Graphics">The graphics card with the most memory.</param>
/// <param name="Memory">The RAM.</param>
/// <param name="Drive">The drive that holds the operating system.</param>
/// <param name="Network">The network adapter that connects this PC to the internet.</param>
public sealed record HardwareReadings(DateTime Time,
    ProcessorReadings Processor,
    GraphicsReadings Graphics,
    MemoryReadings Memory,
    DriveReadings Drive,
    NetworkReadings Network);

/// <summary>The readings of the processor.</summary>
public sealed record ProcessorReadings(string Name,
    float? Temperature,
    float? Load,
    float? BusiestCore,
    float? Clock,
    float? Power,
    float? Voltage,
    float? Fan);

/// <summary>The readings of a graphics card.</summary>
public sealed record GraphicsReadings(string Identifier,
    string FullName,
    string Name,
    float? Temperature,
    float? HotSpot,
    float? Load,
    float? Clock,
    float? Power,
    float? Fan,
    float? MemoryTemperature,
    float? MemoryClock,
    float? MemoryUsed,
    float? MemoryTotal);

/// <summary>The readings of the RAM.</summary>
public sealed record MemoryReadings(string Name, float? Used, float? Total);

/// <summary>The readings of a drive.</summary>
public sealed record DriveReadings(string Name, float? Temperature, float? UsedShare, float? Activity, float? ReadSpeed, float? WriteSpeed);

/// <summary>The readings of a network adapter.</summary>
public sealed record NetworkReadings(string Name, float? Download, float? Upload);

/// <summary>
/// The temperatures in degrees Celsius from which a part counts as hot.
/// </summary>
public static class HotLimits
{
    /// <summary>The limit of the processor.</summary>
    public const float Processor = 85;

    /// <summary>The limit of the graphics chip.</summary>
    public const float Graphics = 78;

    /// <summary>The limit of the hottest point on the graphics chip.</summary>
    public const float HotSpot = 90;

    /// <summary>The limit of the memory on the graphics card.</summary>
    public const float VideoMemory = 95;

    /// <summary>The limit of a drive without moving parts.</summary>
    public const float SolidStateDrive = 70;

    /// <summary>The limit of a drive with spinning disks.</summary>
    public const float HardDrive = 55;
}
