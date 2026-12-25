// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// The options for the detail level, the size and the transparency of cards.
/// </summary>
public sealed partial class LookOptions : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public LookOptions()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
