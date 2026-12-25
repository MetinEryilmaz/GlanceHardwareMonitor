// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreHardwareMonitor.Avalonia.Mvvm.Formatting;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// A name and value on a card.
/// </summary>
public sealed class MetricViewModel : ObservableObject
{
    private string _label;
    private string _value = DashboardFormatter.Missing;
    private bool _isHot;
    private bool _isMissing = true;

    /// <summary>Gets the name of the reading.</summary>
    public string Label
    {
        get { return _label; }
        private set { SetProperty(ref _label, value); }
    }

    /// <summary>Gets the formatted reading.</summary>
    public string Value
    {
        get { return _value; }
        private set { SetProperty(ref _value, value); }
    }

    /// <summary>Gets whether the reading is a temperature at or above its limit.</summary>
    public bool IsHot
    {
        get { return _isHot; }
        private set { SetProperty(ref _isHot, value); }
    }

    /// <summary>Gets whether there is no reading.</summary>
    public bool IsMissing
    {
        get { return _isMissing; }
        private set
        {
            if (SetProperty(ref _isMissing, value))
                OnPropertyChanged(nameof(MissingReason));
        }
    }

    /// <summary>Gets why there is no reading. A null value indicates that there is one.</summary>
    public string MissingReason => IsMissing ? LanguageResources.ReadingNeedsDriver : null;

    /// <summary>
    /// Shows a new reading.
    /// </summary>
    /// <param name="label">The name of the reading.</param>
    /// <param name="value">The formatted reading.</param>
    /// <param name="isHot">Whether it is a temperature at or above its limit.</param>
    public void Update(string label, string value, bool isHot = false)
    {
        Label = label;
        Value = value;
        IsHot = isHot;
        IsMissing = value == DashboardFormatter.Missing;
    }
}

/// <summary>
/// The large card of the processor or the graphics card.
/// </summary>
public sealed class HeroCardViewModel : ObservableObject
{
    /// <summary>
    /// The time that the graph covers.
    /// </summary>
    public static readonly TimeSpan GraphSpan = TimeSpan.FromMinutes(1);

    private readonly List<GraphSample> _history = new();

    private string _title;
    private string _device;
    private string _temperature = DashboardFormatter.Missing;
    private string _temperatureUnit;
    private string _temperatureRange;
    private string _loadRange;
    private bool _hasTemperature;
    private bool _isHot;
    private bool _isAvailable = true;
    private IReadOnlyList<GraphSample> _samples = Array.Empty<GraphSample>();

    /// <summary>
    /// Creates a card.
    /// </summary>
    /// <param name="metricCount">The number of small readings beside the temperature.</param>
    public HeroCardViewModel(int metricCount)
    {
        Metrics = Enumerable.Range(0, metricCount).Select(_ => new MetricViewModel()).ToArray();
    }

    /// <summary>Gets the small readings beside the temperature.</summary>
    public IReadOnlyList<MetricViewModel> Metrics { get; }

    /// <summary>Gets the name of the part.</summary>
    public string Title
    {
        get { return _title; }
        set { SetProperty(ref _title, value); }
    }

    /// <summary>Gets the name of the device.</summary>
    public string Device
    {
        get { return _device; }
        set { SetProperty(ref _device, value); }
    }

    /// <summary>Gets the temperature without its unit.</summary>
    public string Temperature
    {
        get { return _temperature; }
        private set { SetProperty(ref _temperature, value); }
    }

    /// <summary>Gets the temperature unit. A null value indicates that there is no temperature.</summary>
    public string TemperatureUnit
    {
        get { return _temperatureUnit; }
        private set { SetProperty(ref _temperatureUnit, value); }
    }

    /// <summary>Gets the text that explains the temperature line.</summary>
    public string TemperatureRange
    {
        get { return _temperatureRange; }
        private set { SetProperty(ref _temperatureRange, value); }
    }

    /// <summary>Gets the text that explains the load bars.</summary>
    public string LoadRange
    {
        get { return _loadRange; }
        private set { SetProperty(ref _loadRange, value); }
    }

    /// <summary>Gets whether there is a temperature reading.</summary>
    public bool HasTemperature
    {
        get { return _hasTemperature; }
        private set
        {
            if (SetProperty(ref _hasTemperature, value))
                OnPropertyChanged(nameof(MissingReason));
        }
    }

    /// <summary>Gets why there is no temperature. A null value indicates that there is one.</summary>
    public string MissingReason => HasTemperature ? null : LanguageResources.ReadingNeedsDriver;

    /// <summary>Gets whether the temperature is at or above its limit.</summary>
    public bool IsHot
    {
        get { return _isHot; }
        private set { SetProperty(ref _isHot, value); }
    }

    /// <summary>Gets whether this PC has the part.</summary>
    public bool IsAvailable
    {
        get { return _isAvailable; }
        set { SetProperty(ref _isAvailable, value); }
    }

    /// <summary>Gets the points of the graph, oldest first.</summary>
    public IReadOnlyList<GraphSample> Samples
    {
        get { return _samples; }
        private set { SetProperty(ref _samples, value); }
    }

    /// <summary>
    /// Shows a new temperature and load and adds them to the graph.
    /// </summary>
    /// <param name="time">The time of the reading.</param>
    /// <param name="temperature">The temperature in degrees Celsius.</param>
    /// <param name="load">The load in percent.</param>
    /// <param name="hotLimit">The temperature in degrees Celsius that counts as hot.</param>
    /// <param name="unit">The unit to show.</param>
    public void Update(DateTime time, float? temperature, float? load, float hotLimit, TemperatureUnit unit)
    {
        // A repeated snapshot only refreshes the texts, for example after the language changed.
        if (_history.Count == 0 || time > _history[^1].Time)
            _history.Add(new GraphSample(time, load, temperature));

        _history.RemoveAll(sample => sample.Time < time - GraphSpan || sample.Time > time);
        Samples = _history.ToArray();

        Temperature = DashboardFormatter.TemperatureNumber(temperature, unit);
        TemperatureUnit = temperature == null ? null : DashboardFormatter.TemperatureSymbol(unit);
        HasTemperature = temperature != null;
        IsHot = temperature >= hotLimit;

        float?[] temperatures = _history.Select(sample => sample.Temperature).Where(value => value != null).ToArray();
        float?[] loads = _history.Select(sample => sample.Load).Where(value => value != null).ToArray();

        TemperatureRange = temperatures.Length == 0
            ? LanguageResources.TemperatureNotAvailable
            : string.Format(CultureInfo.CurrentCulture,
                LanguageResources.GraphTemperatureFormat,
                DashboardFormatter.TemperatureNumber(temperatures.Min(), unit),
                DashboardFormatter.Temperature(temperatures.Max(), unit));

        LoadRange = loads.Length == 0
            ? LanguageResources.MetricLoad
            : string.Format(CultureInfo.CurrentCulture, LanguageResources.GraphLoadFormat, loads.Min(), loads.Max());
    }
}
