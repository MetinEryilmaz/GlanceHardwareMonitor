// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows the cards of the overlay side by side.
/// </summary>
public sealed partial class OverlayStrip : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public OverlayStrip()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
