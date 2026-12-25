// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// A picture of a desktop for previews.
/// </summary>
public sealed partial class DesktopPicture : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public DesktopPicture()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
