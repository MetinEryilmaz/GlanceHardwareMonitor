// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows a preview of the overlay and its settings.
/// </summary>
public sealed partial class OverlayPage : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public OverlayPage()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
