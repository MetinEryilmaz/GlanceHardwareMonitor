// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows a preview of the widgets and their settings.
/// </summary>
public sealed partial class WidgetsPage : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public WidgetsPage()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
