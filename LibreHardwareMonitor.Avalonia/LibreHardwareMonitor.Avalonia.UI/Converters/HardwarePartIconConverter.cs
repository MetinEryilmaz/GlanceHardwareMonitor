// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.UI.Converters;

/// <summary>
/// Converts a hardware part to the outline of its icon on a square with 24 units.
/// </summary>
public sealed class HardwarePartIconConverter : IValueConverter
{
    private static readonly Dictionary<HardwarePart, Geometry> Icons = new Dictionary<HardwarePart, string>
    {
        [HardwarePart.Frames] = "M3 18A9.5 9.5 0 1 1 21 18 M12 15L16 9 M5.5 11.5L7 12.5 M12 5.5V7.5",
        [HardwarePart.Processor] = "M7 7H17V17H7Z M10 3V7 M14 3V7 M10 17V21 M14 17V21 M3 10H7 M3 14H7 M17 10H21 M17 14H21",
        [HardwarePart.Graphics] = "M3 4V20 M3 7H21V16H3 M7 16V19H13V16 M15 11.5A3 3 0 1 1 9 11.5A3 3 0 1 1 15 11.5Z",
        [HardwarePart.VideoMemory] = "M3 4V20 M3 7H21V16H3 M7 16V19H13V16 M8 10V13 M12 10V13 M16 10V13",
        [HardwarePart.Memory] = "M2 7H22V16H2Z M6 10V13 M10 10V13 M14 10V13 M18 10V13 M6 16V19 M10 16V19 M14 16V19 M18 16V19",
        [HardwarePart.Storage] = "M4 6C4 3 20 3 20 6V18C20 21 4 21 4 18Z M4 6C4 9 20 9 20 6 M4 12C4 15 20 15 20 12",
        [HardwarePart.Network] = "M7 20V5 M3 9L7 5L11 9 M17 4V19 M13 15L17 19L21 15",
        [HardwarePart.Power] = "M13 2L5 14H11L10 22L19 10H13Z"
    }.ToDictionary(icon => icon.Key, icon => (Geometry)StreamGeometry.Parse(icon.Value));

    /// <inheritdoc/>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is HardwarePart part ? Icons.GetValueOrDefault(part) : null;

    /// <inheritdoc/>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
