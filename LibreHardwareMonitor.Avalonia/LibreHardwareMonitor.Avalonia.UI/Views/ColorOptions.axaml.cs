// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// The options for the colours of cards.
/// </summary>
public sealed partial class ColorOptions : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public ColorOptions()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
