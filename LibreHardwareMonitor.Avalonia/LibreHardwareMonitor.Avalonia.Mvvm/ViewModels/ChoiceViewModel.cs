// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// One option in a row of options.
/// </summary>
public sealed class ChoiceViewModel : ObservableObject
{
    private readonly Func<string> _getLabel;
    private readonly Func<bool> _getIsSelected;
    private readonly Action _select;

    /// <summary>
    /// Creates an option.
    /// </summary>
    /// <param name="group">The name that all options of the row share.</param>
    /// <param name="getLabel">Gets the text in the current language.</param>
    /// <param name="getIsSelected">Gets whether the option is selected.</param>
    /// <param name="select">Selects the option.</param>
    public ChoiceViewModel(string group, Func<string> getLabel, Func<bool> getIsSelected, Action select)
    {
        Group = group;
        _getLabel = getLabel;
        _getIsSelected = getIsSelected;
        _select = select;
    }

    /// <summary>Gets the name that all options of the row share.</summary>
    public string Group { get; }

    /// <summary>Gets the text.</summary>
    public string Label => _getLabel();

    /// <summary>Gets or sets whether the option is selected. Another option takes the selection away.</summary>
    public bool IsSelected
    {
        get { return _getIsSelected(); }
        set
        {
            if (value && !_getIsSelected())
                _select();
        }
    }

    /// <summary>
    /// Creates a row of options.
    /// </summary>
    /// <typeparam name="T">The type of the setting.</typeparam>
    /// <param name="group">A name for the row.</param>
    /// <param name="get">Gets the current value of the setting.</param>
    /// <param name="set">Changes the setting.</param>
    /// <param name="getLabel">Gets the text for a value in the current language.</param>
    /// <returns>One option for each value.</returns>
    internal static IReadOnlyList<ChoiceViewModel> Create<T>(string group, Func<T> get, Action<T> set, Func<T, string> getLabel)
        where T : struct, Enum
    {
        return Enum.GetValues<T>()
            .Select(value => new ChoiceViewModel(group, () => getLabel(value), () => EqualityComparer<T>.Default.Equals(get(), value), () => set(value)))
            .ToArray();
    }

    /// <summary>
    /// Creates a row of displays that starts with an automatic choice.
    /// </summary>
    internal static IReadOnlyList<ChoiceViewModel> CreateDisplays(string group, IReadOnlyList<OverlayDisplay> displays, Func<string> getAutomaticLabel, Func<OverlayDisplay> get, Action<OverlayDisplay> set)
    {
        return
        [
            new ChoiceViewModel(group, getAutomaticLabel, () => get() == null, () => set(null)),
            .. displays.Select((display, index) => new ChoiceViewModel(group,
                () => string.Format(CultureInfo.CurrentCulture, LanguageResources.OverlayDisplayFormat, index + 1, display.Name, display.Width, display.Height),
                () => get() == display,
                () => set(display)))
        ];
    }

    /// <summary>
    /// Shows the current label and selection.
    /// </summary>
    internal void Refresh()
    {
        OnPropertyChanged(nameof(Label));
        OnPropertyChanged(nameof(IsSelected));
    }
}
