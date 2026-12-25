// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using LibreHardwareMonitor.Avalonia.UI.Services;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows the widgets on a grid.
/// </summary>
public sealed partial class WidgetGrid : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public WidgetGrid()
    {
        AvaloniaXamlLoader.Load(this);
        _ = new CardStyler(this);
    }
}
