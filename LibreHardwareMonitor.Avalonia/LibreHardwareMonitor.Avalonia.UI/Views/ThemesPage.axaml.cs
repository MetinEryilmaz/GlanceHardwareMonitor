// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows the themes with a preview of each.
/// </summary>
public sealed partial class ThemesPage : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public ThemesPage()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
