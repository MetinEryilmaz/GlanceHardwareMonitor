// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Hardware;

namespace LibreHardwareMonitor.Avalonia.Mvvm.Services;

/// <summary>
/// A device with its sensors in one list.
/// </summary>
internal sealed record HardwareDevice(string Identifier, string Name, HardwareType Type, List<SensorTreeNodeSnapshot> Sensors)
{
    /// <summary>
    /// Gets the reading of the first name that has one.
    /// </summary>
    public float? First(SensorType type, params string[] names)
    {
        foreach (string name in names)
        {
            if (Sensors.Find(sensor => sensor.SensorType == type && sensor.Name == name && IsReading(sensor.Value))?.Value is { } value)
                return value;
        }

        return null;
    }

    /// <summary>
    /// Gets the highest reading of a type.
    /// </summary>
    public float? Highest(SensorType type, Predicate<string> filter = null)
    {
        return Sensors.Where(sensor => sensor.SensorType == type && IsReading(sensor.Value) && (filter == null || filter(sensor.Name)))
            .Max(sensor => sensor.Value);
    }

    private static bool IsReading(float? value) => value is { } number && float.IsFinite(number);
}

/// <summary>
/// Picks the readings that matter from the sensor tree. The sensors have different names on different hardware.
/// </summary>
internal static class HardwareReader
{
    /// <summary>
    /// Lists all devices of a sensor tree, including devices inside of other devices.
    /// </summary>
    public static List<HardwareDevice> GetDevices(SensorTreeSnapshot snapshot)
    {
        List<HardwareDevice> devices = new();

        foreach (SensorTreeNodeSnapshot root in snapshot.Roots)
            Collect(root, devices);

        return devices;
    }

    /// <summary>
    /// Reads all parts.
    /// </summary>
    /// <param name="snapshot">The sensor tree.</param>
    /// <param name="devices">The devices of the sensor tree.</param>
    /// <param name="processorClock">The processor clock that Windows reports, for a PC without a sensor driver.</param>
    /// <returns>The readings.</returns>
    public static HardwareReadings Read(SensorTreeSnapshot snapshot, List<HardwareDevice> devices, double? processorClock)
    {
        return new HardwareReadings(snapshot.Updated,
            ReadProcessor(devices, (float?)processorClock),
            ReadGraphics(devices),
            ReadMemory(devices, snapshot.MemoryName),
            ReadDrive(FindByRole(devices, snapshot, HardwareType.Storage, DeviceRole.SystemDrive)),
            ReadNetwork(FindByRole(devices, snapshot, HardwareType.Network, DeviceRole.ActiveNetwork)));
    }

    /// <summary>
    /// Gets the first reading with one of the names from all devices of a type.
    /// </summary>
    public static float? First(List<HardwareDevice> devices, HardwareType type, SensorType sensorType, params string[] names)
    {
        return devices.Where(device => device.Type == type).Select(device => device.First(sensorType, names)).FirstOrDefault(value => value != null);
    }

    /// <summary>
    /// Gets the temperature of a drive.
    /// </summary>
    public static float? GetDriveTemperature(HardwareDevice drive)
    {
        // Drives also list their limits as temperatures. Those are not readings.
        return drive.First(SensorType.Temperature, "Temperature", "Composite Temperature", "Temperature #1") ??
               drive.Highest(SensorType.Temperature, name => !name.StartsWith("Warning", StringComparison.Ordinal) &&
                                                             !name.StartsWith("Critical", StringComparison.Ordinal));
    }

    private static ProcessorReadings ReadProcessor(List<HardwareDevice> devices, float? windowsClock)
    {
        HardwareDevice processor = devices.Find(device => device.Type == HardwareType.Cpu);

        if (processor == null)
            return null;

        float? temperature = processor.First(SensorType.Temperature, "Core (Tctl/Tdie)", "Core (Tdie)", "CPU Package", "Core Average", "Core (Tctl)") ??
                             processor.Highest(SensorType.Temperature);

        // Without a driver some of these sensors report zero instead of nothing.
        float? clock = Positive(processor.First(SensorType.Clock, "Cores (Average)") ?? processor.Highest(SensorType.Clock));

        float? voltage = Positive(processor.First(SensorType.Voltage, "Core (SVI2 TFN)", "CPU Core") ??
                                  processor.Highest(SensorType.Voltage) ??
                                  First(devices, HardwareType.SuperIO, SensorType.Voltage, "Vcore", "CPU Core", "CPU VCore"));

        return new ProcessorReadings(Shorten(processor.Name, "AMD ", "Intel "),
            temperature,
            processor.First(SensorType.Load, "CPU Total"),
            processor.First(SensorType.Load, "CPU Core Max"),
            clock ?? windowsClock,
            Positive(processor.First(SensorType.Power, "Package", "CPU Package")),
            voltage,
            First(devices, HardwareType.SuperIO, SensorType.Fan, "CPU Fan", "CPU"));
    }

    private static GraphicsReadings ReadGraphics(List<HardwareDevice> devices)
    {
        // Prefer the adapter with the most memory over one that is built into the processor.
        HardwareDevice graphics = devices
            .Where(device => device.Type is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel)
            .MaxBy(device => device.First(SensorType.Data, "GPU Memory Total") ?? 0);

        if (graphics == null)
            return null;

        return new GraphicsReadings(graphics.Identifier,
            graphics.Name,
            Shorten(graphics.Name, "NVIDIA ", "AMD ", "Intel "),
            graphics.First(SensorType.Temperature, "GPU Core") ?? graphics.Highest(SensorType.Temperature),
            graphics.First(SensorType.Temperature, "GPU Hot Spot"),
            graphics.First(SensorType.Load, "GPU Core", "D3D 3D"),
            graphics.First(SensorType.Clock, "GPU Core"),
            graphics.First(SensorType.Power, "GPU Package", "GPU Core"),
            graphics.Highest(SensorType.Fan),
            graphics.First(SensorType.Temperature, "GPU Memory Junction", "GPU Memory"),
            graphics.First(SensorType.Clock, "GPU Memory"),
            graphics.First(SensorType.Data, "GPU Memory Used", "D3D Dedicated Memory Used"),
            graphics.First(SensorType.Data, "GPU Memory Total"));
    }

    private static MemoryReadings ReadMemory(List<HardwareDevice> devices, string name)
    {
        // The virtual memory has sensors with the same names.
        HardwareDevice memory = devices.Find(device => device.Type == HardwareType.Memory && device.Name == "Total Memory");

        if (memory == null)
            return null;

        float? used = memory.First(SensorType.Data, "Memory Used");

        return new MemoryReadings(name, used, used + memory.First(SensorType.Data, "Memory Available"));
    }

    private static DriveReadings ReadDrive(HardwareDevice drive)
    {
        if (drive == null)
            return null;

        return new DriveReadings(drive.Name,
            GetDriveTemperature(drive),
            drive.First(SensorType.Load, "Used Space"),
            drive.First(SensorType.Load, "Total Activity"),
            drive.First(SensorType.Throughput, "Read Rate"),
            drive.First(SensorType.Throughput, "Write Rate"));
    }

    private static NetworkReadings ReadNetwork(HardwareDevice network)
    {
        return network == null
            ? null
            : new NetworkReadings(network.Name,
                network.First(SensorType.Throughput, "Download Speed"),
                network.First(SensorType.Throughput, "Upload Speed"));
    }

    private static HardwareDevice FindByRole(List<HardwareDevice> devices, SensorTreeSnapshot snapshot, HardwareType type, DeviceRole role)
    {
        return devices.Find(device => device.Type == type && snapshot.Roles.TryGetValue(device.Identifier, out DeviceRole found) && found == role);
    }

    private static float? Positive(float? value) => value > 0 ? value : null;

    private static string Shorten(string name, params string[] prefixes)
    {
        string prefix = Array.Find(prefixes, candidate => name.StartsWith(candidate, StringComparison.Ordinal));

        return prefix == null ? name : name[prefix.Length..];
    }

    private static void Collect(SensorTreeNodeSnapshot node, List<HardwareDevice> devices)
    {
        if (node.Kind == SensorTreeNodeKind.Hardware && node.HardwareType is { } type)
        {
            devices.Add(new HardwareDevice(node.Identifier,
                node.Name,
                type,
                node.Children.Where(child => child.Kind == SensorTreeNodeKind.Category).SelectMany(category => category.Children).ToList()));
        }

        foreach (SensorTreeNodeSnapshot child in node.Children)
        {
            if (child.Kind != SensorTreeNodeKind.Category)
                Collect(child, devices);
        }
    }
}
