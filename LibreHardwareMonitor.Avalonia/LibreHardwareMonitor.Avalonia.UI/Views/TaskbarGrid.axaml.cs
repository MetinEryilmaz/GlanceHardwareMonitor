// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows the most important numbers in two very small rows.
/// </summary>
public sealed partial class TaskbarGrid : UserControl
{
    /// <summary>Defines the <see cref="IsOnLightTaskbar"/> property.</summary>
    public static readonly StyledProperty<bool> IsOnLightTaskbarProperty = AvaloniaProperty.Register<TaskbarGrid, bool>(nameof(IsOnLightTaskbar));

    /// <summary>Defines the <see cref="ColumnSpacing"/> property.</summary>
    public static readonly StyledProperty<double> ColumnSpacingProperty = AvaloniaProperty.Register<TaskbarGrid, double>(nameof(ColumnSpacing), 12);

    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public TaskbarGrid()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>Gets or sets whether the numbers need a dark background, because the taskbar is light.</summary>
    public bool IsOnLightTaskbar
    {
        get { return GetValue(IsOnLightTaskbarProperty); }
        set { SetValue(IsOnLightTaskbarProperty, value); }
    }

    /// <summary>Gets or sets the distance between two columns.</summary>
    public double ColumnSpacing
    {
        get { return GetValue(ColumnSpacingProperty); }
        set { SetValue(ColumnSpacingProperty, value); }
    }
}
