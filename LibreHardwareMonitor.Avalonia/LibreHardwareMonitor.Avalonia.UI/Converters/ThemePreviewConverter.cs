// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using Avalonia.Data.Converters;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.UI.Services;

namespace LibreHardwareMonitor.Avalonia.UI.Converters;

/// <summary>
/// Converts a theme preference to the theme that its preview shows.
/// </summary>
public sealed class ThemePreviewConverter : IValueConverter
{
    /// <inheritdoc/>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        ThemeVariants.GetForPreview(value is AppTheme theme ? theme : AppTheme.System);

    /// <inheritdoc/>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
