// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// Keeps the largest width that its content ever had, so that nothing beside it moves when a number gets shorter.
/// </summary>
public sealed class SteadyWidth : Decorator
{
    private double _width;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);
        _width = Math.Max(_width, size.Width);

        return size.WithWidth(_width);
    }
}
