// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows what each app uses, with groups that can be opened.
/// </summary>
public sealed partial class AppUsageCard : UserControl
{
    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public AppUsageCard()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>
    /// The width below which the table leaves out a column.
    /// </summary>
    private const double CompactWidth = 700;

    /// <summary>
    /// The width below which the columns move closer together.
    /// </summary>
    private const double MediumWidth = 880;

    /// <inheritdoc/>
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Classes.Set("compact", e.NewSize.Width < CompactWidth);
        Classes.Set("medium", e.NewSize.Width is >= CompactWidth and < MediumWidth);
    }
}
