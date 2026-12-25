// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows the most important readings at a glance.
/// </summary>
public sealed partial class DashboardView : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public DashboardView()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
