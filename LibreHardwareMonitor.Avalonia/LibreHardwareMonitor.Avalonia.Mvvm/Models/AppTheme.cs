// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Mvvm.Models;

/// <summary>
/// The application theme preferences.
/// </summary>
public enum AppTheme
{
    /// <summary>
    /// Follows the system theme.
    /// </summary>
    System,

    /// <summary>
    /// Uses the light theme.
    /// </summary>
    Light,

    /// <summary>
    /// Uses the dark theme.
    /// </summary>
    Dark,

    /// <summary>
    /// Uses the soft greys of the dark theme of the Windows Forms application.
    /// </summary>
    ClassicDark,

    /// <summary>
    /// Uses the black background and the bright colours of the black theme of the Windows Forms application.
    /// </summary>
    ClassicBlack
}
