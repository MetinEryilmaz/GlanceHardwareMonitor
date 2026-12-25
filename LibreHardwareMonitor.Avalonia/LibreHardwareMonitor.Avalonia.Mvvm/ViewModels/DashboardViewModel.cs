// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Formatting;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Services;
using LibreHardwareMonitor.Hardware;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// A row of the temperatures card.
/// </summary>
public sealed class TemperatureRowViewModel : ObservableObject
{
    /// <summary>
    /// The time between two points of the small graph.
    /// </summary>
    private static readonly TimeSpan PointInterval = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The number of points that cover one hour.
    /// </summary>
    private const int MaximumPoints = 360;

    private readonly List<float> _points = new();

    private DateTime _lastPoint;
    private string _name;
    private string _value;
    private string _device;
    private TemperatureLevel _level;
    private IReadOnlyList<float> _history = Array.Empty<float>();

    /// <summary>
    /// Creates a row.
    /// </summary>
    /// <param name="key">The identifier of the reading.</param>
    public TemperatureRowViewModel(string key)
    {
        Key = key;
    }

    /// <summary>Gets the identifier of the reading.</summary>
    public string Key { get; }

    /// <summary>Gets the name of the part.</summary>
    public string Name
    {
        get { return _name; }
        private set { SetProperty(ref _name, value); }
    }

    /// <summary>Gets the name of the device.</summary>
    public string Device
    {
        get { return _device; }
        private set { SetProperty(ref _device, value); }
    }

    /// <summary>Gets the formatted temperature.</summary>
    public string Value
    {
        get { return _value; }
        private set { SetProperty(ref _value, value); }
    }

    /// <summary>Gets how the temperature compares with the limits of the part.</summary>
    public TemperatureLevel Level
    {
        get { return _level; }
        private set
        {
            if (!SetProperty(ref _level, value))
                return;

            OnPropertyChanged(nameof(IsWarm));
            OnPropertyChanged(nameof(IsHot));
            OnPropertyChanged(nameof(IsMissing));
        }
    }

    /// <summary>Gets whether the temperature is higher than usual.</summary>
    public bool IsWarm => Level == TemperatureLevel.Warm;

    /// <summary>Gets whether the temperature is at or above the hot limit.</summary>
    public bool IsHot => Level == TemperatureLevel.Hot;

    /// <summary>Gets whether there is no reading.</summary>
    public bool IsMissing => Level == TemperatureLevel.Unknown;

    /// <summary>Gets the temperatures of the last hour in degrees Celsius.</summary>
    public IReadOnlyList<float> History
    {
        get { return _history; }
        private set { SetProperty(ref _history, value); }
    }

    /// <summary>
    /// Shows a new reading.
    /// </summary>
    internal void Update(DateTime time, TemperatureReading reading, TemperatureUnit unit)
    {
        Name = reading.Name;
        Device = reading.Device;
        Value = DashboardFormatter.Temperature(reading.Value, unit);
        Level = reading.Value switch
        {
            null => TemperatureLevel.Unknown,
            { } value when value >= reading.HotLimit => TemperatureLevel.Hot,
            { } value when value >= reading.WarmLimit => TemperatureLevel.Warm,
            _ => TemperatureLevel.Cool
        };

        // Fill the first minute with every reading, so that a line shows up right away.
        if (reading.Value == null || (_points.Count >= 6 && time - _lastPoint < PointInterval) || time <= _lastPoint)
            return;

        _lastPoint = time;
        _points.Add(reading.Value.Value);

        if (_points.Count > MaximumPoints)
            _points.RemoveAt(0);

        History = _points.ToArray();
    }
}

/// <summary>
/// A temperature together with the limits of its part in degrees Celsius.
/// </summary>
internal sealed record TemperatureReading(string Key, string Name, string Device, float? Value, float WarmLimit, float HotLimit);

/// <summary>
/// A row of the drives card.
/// </summary>
public sealed class DriveRowViewModel : ObservableObject
{
    private string _name;
    private string _text;
    private string _details;
    private double _fill;

    /// <summary>
    /// Creates a row.
    /// </summary>
    /// <param name="key">The identifier of the drive.</param>
    public DriveRowViewModel(string key)
    {
        Key = key;
    }

    /// <summary>Gets the identifier of the drive.</summary>
    public string Key { get; }

    /// <summary>Gets the name of the drive.</summary>
    public string Name
    {
        get { return _name; }
        set { SetProperty(ref _name, value); }
    }

    /// <summary>Gets how full the drive is.</summary>
    public string Text
    {
        get { return _text; }
        set { SetProperty(ref _text, value); }
    }

    /// <summary>Gets the device name and the free space.</summary>
    public string Details
    {
        get { return _details; }
        set { SetProperty(ref _details, value); }
    }

    /// <summary>Gets the used share from 0 to 100.</summary>
    public double Fill
    {
        get { return _fill; }
        set { SetProperty(ref _fill, value); }
    }
}

/// <summary>
/// Turns the sensor tree into the cards of the dashboard.
/// </summary>
public sealed class DashboardViewModel : ObservableObject
{
    private double? _processorClock;
    private string _download = DashboardFormatter.Missing;
    private string _upload = DashboardFormatter.Missing;
    private string _networkDevice;
    private bool _hasMissingTemperatures;
    private SensorTreeSnapshot _latest;
    private TemperatureUnit _temperatureUnit;

    /// <summary>Gets the latest readings. A null value indicates that there are none yet.</summary>
    public HardwareReadings Readings { get; private set; }

    /// <summary>Gets the processor card.</summary>
    public HeroCardViewModel Processor { get; } = new(6);

    /// <summary>Gets the graphics card.</summary>
    public HeroCardViewModel Graphics { get; } = new(6);

    /// <summary>Gets the rows of the temperatures card.</summary>
    public ObservableCollection<TemperatureRowViewModel> Temperatures { get; } = new();

    /// <summary>Gets the rows of the drives card.</summary>
    public ObservableCollection<DriveRowViewModel> Drives { get; } = new();

    /// <summary>Gets the download speed.</summary>
    public string Download
    {
        get { return _download; }
        private set { SetProperty(ref _download, value); }
    }

    /// <summary>Gets the upload speed.</summary>
    public string Upload
    {
        get { return _upload; }
        private set { SetProperty(ref _upload, value); }
    }

    /// <summary>Gets the name of the network adapter in use.</summary>
    public string NetworkDevice
    {
        get { return _networkDevice; }
        private set { SetProperty(ref _networkDevice, value); }
    }

    /// <summary>Gets whether some temperatures could not be read.</summary>
    public bool HasMissingTemperatures
    {
        get { return _hasMissingTemperatures; }
        private set { SetProperty(ref _hasMissingTemperatures, value); }
    }

    /// <summary>Gets or sets the unit for all temperatures.</summary>
    public TemperatureUnit TemperatureUnit
    {
        get { return _temperatureUnit; }
        set
        {
            if (SetProperty(ref _temperatureUnit, value))
                Refresh();
        }
    }

    /// <summary>
    /// Sets the processor clock that Windows reports. It stands in while no sensor driver is available.
    /// </summary>
    /// <param name="megahertz">The clock in megahertz. A null value indicates that it is unknown.</param>
    public void SetProcessorClock(double? megahertz)
    {
        _processorClock = megahertz;
    }

    /// <summary>
    /// Shows a new sensor reading.
    /// </summary>
    /// <param name="snapshot">The sensor tree.</param>
    public void Apply(SensorTreeSnapshot snapshot)
    {
        _latest = snapshot;

        List<HardwareDevice> devices = HardwareReader.GetDevices(snapshot);
        Readings = HardwareReader.Read(snapshot, devices, _processorClock);

        List<TemperatureReading> temperatures = new();

        ApplyMotherboard(devices, temperatures);
        ApplyDrives(devices, snapshot.Roles, temperatures);
        ApplyProcessor(snapshot.Updated, Readings.Processor);
        ApplyGraphics(snapshot.Updated, Readings.Graphics, temperatures);
        ApplyNetwork(Readings.Network);

        Synchronize(Temperatures, temperatures, row => row.Key, reading => reading.Key, reading => new TemperatureRowViewModel(reading.Key),
            (row, reading) => row.Update(snapshot.Updated, reading, TemperatureUnit));

        HasMissingTemperatures = temperatures.Any(reading => reading.Value == null);
    }

    /// <summary>
    /// Shows the latest reading again, for example after the language changed.
    /// </summary>
    public void Refresh()
    {
        if (_latest != null)
            Apply(_latest);
    }

    /// <summary>
    /// Makes the rows of a list match new data. Keeps rows that still exist, so that they keep their state.
    /// </summary>
    internal static void Synchronize<TRow, TData>(ObservableCollection<TRow> rows,
        IReadOnlyList<TData> data,
        Func<TRow, string> rowKey,
        Func<TData, string> dataKey,
        Func<TData, TRow> create,
        Action<TRow, TData> update)
    {
        for (int index = 0; index < data.Count; index++)
        {
            string key = dataKey(data[index]);
            int found = index;

            while (found < rows.Count && rowKey(rows[found]) != key)
                found++;

            if (found == rows.Count)
                rows.Insert(index, create(data[index]));
            else if (found != index)
                rows.Move(found, index);

            update(rows[index], data[index]);
        }

        while (rows.Count > data.Count)
            rows.RemoveAt(rows.Count - 1);
    }

    private void ApplyProcessor(DateTime time, ProcessorReadings processor)
    {
        Processor.IsAvailable = processor != null;

        if (processor == null)
            return;

        Processor.Title = LanguageResources.CardProcessor;
        Processor.Device = processor.Name;
        Processor.Update(time, processor.Temperature, processor.Load, HotLimits.Processor, TemperatureUnit);

        Processor.Metrics[0].Update(LanguageResources.MetricLoad, DashboardFormatter.Percent(processor.Load));
        Processor.Metrics[1].Update(LanguageResources.MetricClock, DashboardFormatter.Clock(processor.Clock));
        Processor.Metrics[2].Update(LanguageResources.MetricPower, DashboardFormatter.Number(processor.Power, "{0:F0} W"));
        Processor.Metrics[3].Update(LanguageResources.MetricVoltage, DashboardFormatter.Number(processor.Voltage, "{0:F2} V"));
        Processor.Metrics[4].Update(LanguageResources.MetricBusiestCore, DashboardFormatter.Percent(processor.BusiestCore));
        Processor.Metrics[5].Update(LanguageResources.MetricFan, DashboardFormatter.Number(processor.Fan, "{0:N0} RPM"));
    }

    private void ApplyGraphics(DateTime time, GraphicsReadings graphics, List<TemperatureReading> temperatures)
    {
        Graphics.IsAvailable = graphics != null;

        if (graphics == null)
            return;

        Graphics.Title = LanguageResources.CardGraphics;
        Graphics.Device = graphics.Name;
        Graphics.Update(time, graphics.Temperature, graphics.Load, HotLimits.Graphics, TemperatureUnit);

        Graphics.Metrics[0].Update(LanguageResources.MetricLoad, DashboardFormatter.Percent(graphics.Load));
        Graphics.Metrics[1].Update(LanguageResources.MetricClock, DashboardFormatter.Clock(graphics.Clock));
        Graphics.Metrics[2].Update(LanguageResources.MetricPower, DashboardFormatter.Number(graphics.Power, "{0:F0} W"));
        Graphics.Metrics[3].Update(LanguageResources.MetricHotSpot,
            DashboardFormatter.Temperature(graphics.HotSpot, TemperatureUnit),
            graphics.HotSpot >= HotLimits.HotSpot);
        Graphics.Metrics[4].Update(LanguageResources.MetricMemory, DashboardFormatter.Size(graphics.MemoryUsed));
        Graphics.Metrics[5].Update(LanguageResources.MetricFan, DashboardFormatter.Number(graphics.Fan, "{0:N0} RPM"));

        if (graphics.MemoryTemperature != null)
        {
            temperatures.Add(new TemperatureReading(graphics.Identifier + "/vram",
                LanguageResources.TemperatureVideoMemory,
                graphics.FullName,
                graphics.MemoryTemperature,
                85,
                HotLimits.VideoMemory));
        }

        if (graphics.HotSpot != null)
        {
            temperatures.Add(new TemperatureReading(graphics.Identifier + "/hotspot",
                LanguageResources.MetricHotSpot,
                graphics.FullName,
                graphics.HotSpot,
                80,
                HotLimits.HotSpot));
        }
    }

    private static void ApplyMotherboard(List<HardwareDevice> devices, List<TemperatureReading> temperatures)
    {
        HardwareDevice board = devices.Find(device => device.Type == HardwareType.Motherboard);

        if (board == null)
            return;

        temperatures.Add(new TemperatureReading("motherboard",
            LanguageResources.TemperatureMotherboard,
            board.Name,
            HardwareReader.First(devices, HardwareType.SuperIO, SensorType.Temperature, "Motherboard", "System", "System #1"),
            50,
            65));

        // These two are missing on many boards, so they only appear with a reading.
        if (HardwareReader.First(devices, HardwareType.SuperIO, SensorType.Temperature, "Chipset", "PCH") is { } chipset)
            temperatures.Add(new TemperatureReading("chipset", LanguageResources.TemperatureChipset, board.Name, chipset, 60, 80));

        if (HardwareReader.First(devices, HardwareType.SuperIO, SensorType.Temperature, "VRM MOS", "VRM", "MOS") is { } powerStages)
            temperatures.Add(new TemperatureReading("powerstages", LanguageResources.TemperaturePowerStages, board.Name, powerStages, 80, 100));
    }

    private void ApplyDrives(List<HardwareDevice> devices, IReadOnlyDictionary<string, DeviceRole> roles, List<TemperatureReading> temperatures)
    {
        List<(HardwareDevice Device, DeviceRole? Role)> drives = devices
            .Where(device => device.Type == HardwareType.Storage)
            .Select(device => (device, roles.TryGetValue(device.Identifier, out DeviceRole role) ? role : (DeviceRole?)null))
            .OrderBy(drive => drive.Item2 != DeviceRole.SystemDrive)
            .ToList();

        // Two drives of the same kind need their own names to tell them apart.
        string GetName((HardwareDevice Device, DeviceRole? Role) drive) => drive.Role switch
        {
            DeviceRole.SystemDrive => LanguageResources.DriveSystem,
            DeviceRole.HardDrive when drives.Count(other => other.Role == drive.Role) == 1 => LanguageResources.DriveHard,
            DeviceRole.SolidStateDrive when drives.Count(other => other.Role == drive.Role) == 1 => LanguageResources.DriveSolidState,
            _ => drive.Device.Name
        };

        foreach ((HardwareDevice Device, DeviceRole? Role) drive in drives)
        {
            float? temperature = HardwareReader.GetDriveTemperature(drive.Device);
            (float warm, float hot) = drive.Role == DeviceRole.HardDrive ? (45f, HotLimits.HardDrive) : (55f, HotLimits.SolidStateDrive);
            temperatures.Add(new TemperatureReading(drive.Device.Identifier, GetName(drive), drive.Device.Name, temperature, warm, hot));
        }

        Synchronize(Drives,
            drives.Where(drive => drive.Device.First(SensorType.Load, "Used Space") != null).ToList(),
            row => row.Key,
            drive => drive.Device.Identifier,
            drive => new DriveRowViewModel(drive.Device.Identifier),
            (row, drive) =>
            {
                float used = drive.Device.First(SensorType.Load, "Used Space") ?? 0;

                row.Name = GetName(drive);
                row.Fill = used;
                row.Text = string.Format(CultureInfo.CurrentCulture, LanguageResources.DriveFullFormat, used);
                row.Details = string.Format(CultureInfo.CurrentCulture,
                    LanguageResources.DriveFreeFormat,
                    drive.Device.Name,
                    DashboardFormatter.Size(drive.Device.First(SensorType.Data, "Free Space")),
                    DashboardFormatter.Size(drive.Device.First(SensorType.Data, "Total Space")));
            });
    }

    private void ApplyNetwork(NetworkReadings network)
    {
        NetworkDevice = network?.Name;
        Download = DashboardFormatter.Speed(network?.Download);
        Upload = DashboardFormatter.Speed(network?.Upload);
    }
}
