// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// The button that starts the application again with administrator rights.
/// </summary>
public sealed partial class AdministratorButton : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public AdministratorButton()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
