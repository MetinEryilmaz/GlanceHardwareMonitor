// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows a small dashboard with example numbers in the colours of a theme.
/// </summary>
public sealed partial class ThemePreview : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public ThemePreview()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
