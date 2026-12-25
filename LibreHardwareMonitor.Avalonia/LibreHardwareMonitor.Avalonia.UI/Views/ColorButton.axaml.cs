// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// A button that shows a colour and opens the choice of another one.
/// </summary>
public sealed partial class ColorButton : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public ColorButton()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
