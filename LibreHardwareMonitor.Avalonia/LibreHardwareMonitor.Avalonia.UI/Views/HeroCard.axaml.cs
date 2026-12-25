// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows the temperature, load and other readings of the processor or the graphics card.
/// </summary>
public sealed partial class HeroCard : UserControl
{
    /// <summary>Defines the <see cref="Accent"/> property.</summary>
    public static readonly StyledProperty<IBrush> AccentProperty = AvaloniaProperty.Register<HeroCard, IBrush>(nameof(Accent));

    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public HeroCard()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>Gets or sets the colour of the part.</summary>
    public IBrush Accent
    {
        get { return GetValue(AccentProperty); }
        set { SetValue(AccentProperty, value); }
    }
}
