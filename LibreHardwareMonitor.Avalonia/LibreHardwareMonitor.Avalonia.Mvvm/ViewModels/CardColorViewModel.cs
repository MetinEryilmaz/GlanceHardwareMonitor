// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// A colour that the user can pick with one click.
/// </summary>
/// <param name="Color">The colour as a hexadecimal value.</param>
/// <param name="PickCommand">The command that uses the colour.</param>
public sealed record ColorSwatch(string Color, IRelayCommand PickCommand);

/// <summary>
/// A colour that the user can change.
/// </summary>
public sealed class CardColorViewModel : ObservableObject
{
    private static readonly string[] SwatchColors =
    [
        "#FF5C5C", "#FF8A5C", "#FFB547", "#FFE14D", "#C6EE4F", "#6FE06A", "#3DDC97", "#2ED9D0",
        "#4FC3FF", "#5C9DFF", "#7B8CFF", "#A987FF", "#D584FF", "#FF7FE0", "#FF7FB0", "#C9A98C",
        "#FFFFFF", "#D5DADF", "#9DB4C8", "#7F8993", "#4A525A", "#262B30", "#121517", "#000000"
    ];

    private readonly Func<string> _getName;
    private readonly Func<string> _getColor;
    private readonly Func<bool> _getIsCustom;
    private readonly Action<string> _setColor;

    // The hue of a grey and the saturation of black exist only here, so that the sliders stay where the user puts them.
    private (double Hue, double Saturation, double Brightness) _mix;

    /// <summary>
    /// Creates the colour.
    /// </summary>
    /// <param name="getName">Gets the name in the current language.</param>
    /// <param name="getColor">Gets the colour in use.</param>
    /// <param name="getIsCustom">Gets whether the user chose the colour.</param>
    /// <param name="setColor">Changes the colour. A null value selects the one of the theme.</param>
    /// <param name="hasOriginal">Whether the theme has a colour for the same purpose.</param>
    internal CardColorViewModel(Func<string> getName, Func<string> getColor, Func<bool> getIsCustom, Action<string> setColor, bool hasOriginal = true)
    {
        _getName = getName;
        _getColor = getColor;
        _getIsCustom = getIsCustom;
        _setColor = setColor;
        _mix = HexColor.ToHsv(Color);
        HasOriginal = hasOriginal;

        ResetCommand = new RelayCommand(() => _setColor(null), () => IsCustom);
        Swatches = SwatchColors.Select(color => new ColorSwatch(color, new RelayCommand(() => _setColor(color)))).ToArray();
    }

    /// <summary>Gets the name.</summary>
    public string Name => _getName();

    /// <summary>Gets the colour in use as a hexadecimal value.</summary>
    public string Color => _getColor();

    /// <summary>Gets whether the user chose the colour.</summary>
    public bool IsCustom => _getIsCustom();

    /// <summary>Gets whether the theme has a colour for the same purpose.</summary>
    public bool HasOriginal { get; }

    /// <summary>Gets the colours to pick.</summary>
    public IReadOnlyList<ColorSwatch> Swatches { get; }

    /// <summary>Gets the command that selects the colour of the theme.</summary>
    public IRelayCommand ResetCommand { get; }

    /// <summary>Gets or sets the written colour. Unfinished input changes nothing.</summary>
    public string Text
    {
        get { return Color; }
        set
        {
            if (HexColor.Normalize(value) is { } color && color != Color)
                _setColor(color);
        }
    }

    /// <summary>Gets or sets the hue from 0 to 360.</summary>
    public double Hue
    {
        get { return _mix.Hue; }
        set { Mix(_mix with { Hue = value }); }
    }

    /// <summary>Gets or sets the saturation in percent.</summary>
    public double Saturation
    {
        get { return _mix.Saturation; }
        set { Mix(_mix with { Saturation = value }); }
    }

    /// <summary>Gets or sets the brightness in percent.</summary>
    public double Brightness
    {
        get { return _mix.Brightness; }
        set { Mix(_mix with { Brightness = value }); }
    }

    /// <summary>
    /// Shows the current name and colour.
    /// </summary>
    internal void Refresh()
    {
        if (ToColor(_mix) != Color)
            _mix = HexColor.ToHsv(Color);

        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Color));
        OnPropertyChanged(nameof(IsCustom));
        OnPropertyChanged(nameof(Text));
        OnPropertyChanged(nameof(Hue));
        OnPropertyChanged(nameof(Saturation));
        OnPropertyChanged(nameof(Brightness));
        ResetCommand.NotifyCanExecuteChanged();
    }

    private static string ToColor((double Hue, double Saturation, double Brightness) mix) => HexColor.FromHsv(mix.Hue, mix.Saturation, mix.Brightness);

    private void Mix((double Hue, double Saturation, double Brightness) mix)
    {
        if (mix == _mix)
            return;

        _mix = mix;

        if (ToColor(mix) != Color)
            _setColor(ToColor(mix));
    }
}
