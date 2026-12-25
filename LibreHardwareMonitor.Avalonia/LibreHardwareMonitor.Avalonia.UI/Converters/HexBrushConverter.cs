// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace LibreHardwareMonitor.Avalonia.UI.Converters;

/// <summary>
/// Converts a hexadecimal colour such as #74B9FF to a brush.
/// </summary>
public sealed class HexBrushConverter : IValueConverter
{
    /// <inheritdoc/>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is string text && Color.TryParse(text, out Color color) ? new SolidColorBrush(color) : null;
    }

    /// <inheritdoc/>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
