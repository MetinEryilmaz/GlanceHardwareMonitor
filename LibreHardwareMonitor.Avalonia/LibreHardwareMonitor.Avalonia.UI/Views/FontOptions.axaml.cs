// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.UI.Application;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// The options for the text on cards.
/// </summary>
public sealed partial class FontOptions : UserControl
{
    // The installed fonts are the same for all pages. The empty name stands for the original font.
    private static readonly Lazy<IReadOnlyList<string>> Fonts = new(() =>
        [string.Empty, .. Global.FontManager.GetSystemFontFamilies().Where(CardStyle.IsUsableFont).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase)]);

    /// <summary>
    /// Loads the XAML and lists the installed fonts.
    /// </summary>
    public FontOptions()
    {
        AvaloniaXamlLoader.Load(this);
        this.FindControl<ComboBox>("FontChoice").ItemsSource = Fonts.Value;
    }
}
