// SPDX-License-Identifier: MPL-2.0

using Avalonia.Platform;
using Avalonia.Styling;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using AvaloniaApplication = Avalonia.Application;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// The themes that Avalonia does not know. DashboardColors.axaml has their colours.
/// </summary>
public static class ThemeVariants
{
    /// <summary>
    /// The soft greys of the dark theme of the Windows Forms application.
    /// </summary>
    public static readonly ThemeVariant ClassicDark = new(nameof(ClassicDark), ThemeVariant.Dark);

    /// <summary>
    /// The black background and the bright colours of the black theme of the Windows Forms application.
    /// </summary>
    public static readonly ThemeVariant ClassicBlack = new(nameof(ClassicBlack), ThemeVariant.Dark);

    /// <summary>
    /// Gets the theme for the application. The system theme keeps following the system.
    /// </summary>
    /// <param name="theme">The preference.</param>
    /// <returns>The theme.</returns>
    public static ThemeVariant Get(AppTheme theme) => theme switch
    {
        AppTheme.Light => ThemeVariant.Light,
        AppTheme.Dark => ThemeVariant.Dark,
        AppTheme.ClassicDark => ClassicDark,
        AppTheme.ClassicBlack => ClassicBlack,
        _ => ThemeVariant.Default
    };

    /// <summary>
    /// Gets the theme for a preview, which has to look like the system even while another theme is in use.
    /// </summary>
    /// <param name="theme">The preference.</param>
    /// <returns>A theme with the same colours.</returns>
    public static ThemeVariant GetForPreview(AppTheme theme)
    {
        ThemeVariant variant = Get(theme);

        if (theme == AppTheme.System)
        {
            PlatformThemeVariant? system = AvaloniaApplication.Current?.PlatformSettings?.GetColorValues().ThemeVariant;
            variant = system == PlatformThemeVariant.Light ? ThemeVariant.Light : ThemeVariant.Dark;
        }

        // Avalonia leaves out some colours in an area that asks for the theme that its window already has.
        return new ThemeVariant($"{theme}Preview", variant);
    }
}
