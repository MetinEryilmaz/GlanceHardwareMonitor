// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.ComponentModel;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// One theme on the themes page.
/// </summary>
public sealed class ThemeChoiceViewModel : ObservableObject
{
    private readonly ThemesViewModel _themes;

    /// <summary>
    /// Creates the choice.
    /// </summary>
    internal ThemeChoiceViewModel(ThemesViewModel themes, AppTheme theme)
    {
        _themes = themes;
        Theme = theme;
    }

    /// <summary>Gets the theme.</summary>
    public AppTheme Theme { get; }

    /// <summary>Gets the name.</summary>
    public string Name => GetName(Theme);

    /// <summary>Gets a short description.</summary>
    public string Note => Theme switch
    {
        AppTheme.Dark => LanguageResources.ThemeModernDarkNote,
        AppTheme.Light => LanguageResources.ThemeModernLightNote,
        AppTheme.ClassicDark => LanguageResources.ThemeClassicDarkNote,
        AppTheme.ClassicBlack => LanguageResources.ThemeClassicBlackNote,
        _ => LanguageResources.ThemeSystemNote
    };

    /// <summary>Gets or sets whether the theme is in use. Another theme takes the selection away.</summary>
    public bool IsSelected
    {
        get { return _themes.Selected == Theme; }
        set
        {
            if (value)
                _themes.Select(Theme);
        }
    }

    /// <summary>
    /// Gets the name of a theme in the current language.
    /// </summary>
    internal static string GetName(AppTheme theme) => theme switch
    {
        AppTheme.Dark => LanguageResources.ThemeModernDark,
        AppTheme.Light => LanguageResources.ThemeModernLight,
        AppTheme.ClassicDark => LanguageResources.ThemeClassicDark,
        AppTheme.ClassicBlack => LanguageResources.ThemeClassicBlack,
        _ => LanguageResources.ThemeSystem
    };

    /// <summary>
    /// Shows the current texts and the current selection.
    /// </summary>
    internal void Refresh()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Note));
        OnPropertyChanged(nameof(IsSelected));
    }
}

/// <summary>
/// The choice of a theme.
/// </summary>
public sealed class ThemesViewModel : ObservableObject
{
    /// <summary>
    /// Creates the choice.
    /// </summary>
    internal ThemesViewModel(AppTheme selected)
    {
        Selected = selected;
        Choices = new[] { AppTheme.Dark, AppTheme.ClassicDark, AppTheme.ClassicBlack, AppTheme.Light, AppTheme.System }
            .Select(theme => new ThemeChoiceViewModel(this, theme))
            .ToArray();
    }

    /// <summary>
    /// Occurs when the user picked another theme.
    /// </summary>
    public event Action<AppTheme> Picked;

    /// <summary>Gets the themes.</summary>
    public IReadOnlyList<ThemeChoiceViewModel> Choices { get; }

    /// <summary>Gets the theme in use.</summary>
    public AppTheme Selected { get; private set; }

    /// <summary>
    /// Uses the theme that the user picked.
    /// </summary>
    internal void Select(AppTheme theme)
    {
        if (theme == Selected)
            return;

        Show(theme);
        Picked?.Invoke(theme);
    }

    /// <summary>
    /// Marks the theme in use.
    /// </summary>
    internal void Show(AppTheme theme)
    {
        Selected = theme;
        Refresh();
    }

    /// <summary>
    /// Shows the current texts and the current selection.
    /// </summary>
    internal void Refresh()
    {
        foreach (ThemeChoiceViewModel choice in Choices)
            choice.Refresh();
    }
}
