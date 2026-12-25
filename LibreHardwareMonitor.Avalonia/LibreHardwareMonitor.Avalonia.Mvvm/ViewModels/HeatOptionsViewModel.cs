// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreHardwareMonitor.Avalonia.Mvvm.Formatting;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// A temperature with a colour that the user can change.
/// </summary>
public sealed class HeatStopViewModel : ObservableObject
{
    private readonly HeatOptionsViewModel _options;
    private readonly int _index;

    /// <summary>
    /// Creates the entry.
    /// </summary>
    /// <param name="options">The options that the entry belongs to.</param>
    /// <param name="index">The place in the list.</param>
    internal HeatStopViewModel(HeatOptionsViewModel options, int index)
    {
        _options = options;
        _index = index;

        Color = new CardColorViewModel(() => _options.Write(Stop.Temperature), () => Stop.Color, () => false, color => _options.Replace(_index, Stop with { Color = color ?? Stop.Color }), false);
        RemoveCommand = new RelayCommand(() => _options.Remove(_index), () => _options.Stops.Count > HeatStyle.MinimumStops);
    }

    /// <summary>Gets the colour. Its name is the temperature.</summary>
    public CardColorViewModel Color { get; }

    /// <summary>Gets or sets the temperature in degrees Celsius.</summary>
    public double Temperature
    {
        get { return Stop.Temperature; }
        set
        {
            if ((int)value != Stop.Temperature)
                _options.Replace(_index, Stop with { Temperature = (int)value });
        }
    }

    /// <summary>Gets the highest temperature.</summary>
    public double MaximumTemperature => HeatStyle.MaximumTemperature;

    /// <summary>Gets the command that takes the colour out of the gradient.</summary>
    public IRelayCommand RemoveCommand { get; }

    private HeatStop Stop => _options.GetStop(_index);

    /// <summary>
    /// Shows the current temperature and colour.
    /// </summary>
    internal void Refresh()
    {
        Color.Refresh();
        OnPropertyChanged(nameof(Temperature));
        RemoveCommand.NotifyCanExecuteChanged();
    }
}

/// <summary>
/// The options for the colours of temperatures.
/// </summary>
public sealed class HeatOptionsViewModel : ObservableObject
{
    private const int ScaleStart = 20;
    private const int ScaleEnd = 100;

    private readonly Func<HeatStyle> _get;
    private readonly Action<HeatStyle> _set;
    private readonly Func<TemperatureUnit> _getUnit;

    /// <summary>
    /// Creates the options.
    /// </summary>
    /// <param name="group">A name that keeps the options apart from those of other places.</param>
    /// <param name="get">Gets the current colours.</param>
    /// <param name="set">Changes the colours.</param>
    /// <param name="getUnit">Gets the unit for the texts.</param>
    internal HeatOptionsViewModel(string group, Func<HeatStyle> get, Action<HeatStyle> set, Func<TemperatureUnit> getUnit)
    {
        _get = get;
        _set = set;
        _getUnit = getUnit;

        AddCommand = new RelayCommand(Add, () => Stops.Count < HeatStyle.MaximumStops);
        Gradients = Enum.GetValues<HeatGradient>()
            .Select(gradient => new ChoiceViewModel(group + "Heat", () => GetName(gradient), () => IsUsed(gradient), () => _set(_get() with { Stops = HeatStyle.GetStops(gradient) })))
            .ToArray();

        Refresh();
    }

    /// <summary>Gets or sets whether the colour of a temperature shows its heat.</summary>
    public bool IsOn
    {
        get { return _get().IsOn; }
        set
        {
            if (value != IsOn)
                _set(_get() with { IsOn = value });
        }
    }

    /// <summary>Gets or sets after how many degrees Celsius the colour changes.</summary>
    public double Step
    {
        get { return _get().Step; }
        set
        {
            if ((int)value != _get().Step)
                _set((_get() with { Step = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written number of degrees.</summary>
    public string StepText
    {
        get
        {
            TemperatureUnit unit = _getUnit();
            double step = unit == TemperatureUnit.Fahrenheit ? Step * 1.8 : Step;

            return string.Format(CultureInfo.CurrentCulture, "{0:0.#}{1}", step, DashboardFormatter.TemperatureSymbol(unit));
        }
    }

    /// <summary>Gets the largest number of degrees.</summary>
    public double MaximumStep => HeatStyle.MaximumStep;

    /// <summary>Gets the ready-made gradients.</summary>
    public IReadOnlyList<ChoiceViewModel> Gradients { get; }

    /// <summary>Gets the colours of the gradient.</summary>
    public ObservableCollection<HeatStopViewModel> Stops { get; } = [];

    /// <summary>Gets the command that adds a colour where the gradient has the most room.</summary>
    public IRelayCommand AddCommand { get; }

    /// <summary>Gets one colour for each degree of the scale.</summary>
    public IReadOnlyList<string> Scale => Enumerable.Range(ScaleStart, ScaleEnd - ScaleStart).Select(temperature => _get().GetColor(temperature)).ToArray();

    /// <summary>Gets the temperature at the start of the scale.</summary>
    public string ScaleStartText => Write(ScaleStart);

    /// <summary>Gets the temperature in the middle of the scale.</summary>
    public string ScaleMiddleText => Write((ScaleStart + ScaleEnd) / 2);

    /// <summary>Gets the temperature at the end of the scale.</summary>
    public string ScaleEndText => Write(ScaleEnd);

    /// <summary>
    /// Shows the current colours.
    /// </summary>
    internal void Refresh()
    {
        while (Stops.Count > _get().GetStops().Count)
            Stops.RemoveAt(Stops.Count - 1);

        while (Stops.Count < _get().GetStops().Count)
            Stops.Add(new HeatStopViewModel(this, Stops.Count));

        foreach (HeatStopViewModel stop in Stops)
            stop.Refresh();

        foreach (ChoiceViewModel gradient in Gradients)
            gradient.Refresh();

        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(Step));
        OnPropertyChanged(nameof(StepText));
        OnPropertyChanged(nameof(Scale));
        OnPropertyChanged(nameof(ScaleStartText));
        OnPropertyChanged(nameof(ScaleMiddleText));
        OnPropertyChanged(nameof(ScaleEndText));
        AddCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Writes a temperature in the unit of the user.
    /// </summary>
    internal string Write(int temperature) => DashboardFormatter.Temperature(temperature, _getUnit());

    /// <summary>
    /// Gets a colour of the gradient.
    /// </summary>
    internal HeatStop GetStop(int index)
    {
        IReadOnlyList<HeatStop> stops = _get().GetStops();

        // An entry that was just removed may still be asked once.
        return stops[Math.Min(index, stops.Count - 1)];
    }

    /// <summary>
    /// Changes a colour. The entries keep their places, so that a slider does not run away while the user moves it.
    /// </summary>
    internal void Replace(int index, HeatStop stop)
    {
        HeatStop[] stops = [.. _get().GetStops()];
        stops[index] = stop;
        _set(_get() with { Stops = stops });
    }

    /// <summary>
    /// Takes a colour out of the gradient.
    /// </summary>
    internal void Remove(int index)
    {
        if (Stops.Count > HeatStyle.MinimumStops)
            _set(_get() with { Stops = _get().GetStops().Where((_, place) => place != index).ToArray() });
    }

    private void Add()
    {
        List<HeatStop> stops = _get().GetStops().OrderBy(stop => stop.Temperature).ToList();
        int gap = Enumerable.Range(1, stops.Count - 1).MaxBy(place => stops[place].Temperature - stops[place - 1].Temperature);
        int temperature = (stops[gap - 1].Temperature + stops[gap].Temperature) / 2;

        // The new colour is already there, so nothing changes until the user edits it.
        stops.Insert(gap, new HeatStop(temperature, (_get() with { Step = 1 }).GetColor(temperature)));
        _set(_get() with { Stops = stops });
    }

    private bool IsUsed(HeatGradient gradient) => _get().GetStops().SequenceEqual(HeatStyle.GetStops(gradient));

    private static string GetName(HeatGradient gradient) => gradient switch
    {
        HeatGradient.BlueToRed => LanguageResources.HeatBlueToRed,
        HeatGradient.GreenToRed => LanguageResources.HeatGreenToRed,
        HeatGradient.WhiteToRed => LanguageResources.HeatWhiteToRed,
        _ => LanguageResources.HeatNeon
    };
}
