// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Sets the order of the parts and what each of them shows.
/// </summary>
public sealed partial class ItemOptions : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public ItemOptions()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
