// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows a preview of the taskbar display and its settings.
/// </summary>
public sealed partial class TaskbarPage : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public TaskbarPage()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
