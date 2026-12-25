// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// The options for the labels and the numbers on cards.
/// </summary>
public sealed partial class NumberOptions : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public NumberOptions()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
