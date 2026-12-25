// SPDX-License-Identifier: MPL-2.0

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;
using LibreHardwareMonitor.Avalonia.UI.Controls;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// Gives the overlay, the widgets or the taskbar display the colours and the text style that the user chose.
/// PartCardStyles.axaml and PartCardTextStyles.axaml have the matching styles.
/// </summary>
internal sealed class CardStyler
{
    private const string FontKey = "CardFontFamily";
    private const string TextKey = "CardTextBrush";
    private const string SoftTextKey = "CardSoftTextBrush";
    private const string HotKey = "CardHotBrush";

    private readonly UserControl _view;
    private readonly Action<PartCardsViewModel> _applied;
    private PartCardsViewModel _cards;
    private (string, TextThickness) _textSize = (string.Empty, TextThickness.Original);

    /// <summary>
    /// Follows the preferences while the view is on the screen.
    /// </summary>
    /// <param name="view">The view with the cards.</param>
    /// <param name="applied">Is called after the preferences changed.</param>
    public CardStyler(UserControl view, Action<PartCardsViewModel> applied = null)
    {
        _view = view;
        _applied = applied;

        view.DataContextChanged += (_, _) => Follow();
        view.AttachedToVisualTree += (_, _) => Follow();
        view.DetachedFromVisualTree += (_, _) => Leave();
    }

    private void Follow()
    {
        Leave();
        _cards = _view.DataContext as PartCardsViewModel;

        if (_cards == null)
            return;

        _cards.PropertyChanged += OnCardsChanged;
        Apply();
    }

    private void Leave()
    {
        if (_cards != null)
            _cards.PropertyChanged -= OnCardsChanged;

        _cards = null;
    }

    private void OnCardsChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PartCardsViewModel.Settings))
            Apply();
    }

    private void Apply()
    {
        CardStyle style = _cards.Settings.Style;

        // These replace the resources of the theme for this view only.
        SetBrush(TextKey, style.TextColor, 1);
        SetBrush(SoftTextKey, style.TextColor, 0.78);
        SetBrush(HotKey, style.HotColor, 1);

        _view.Classes.Set("lightText", style.Thickness == TextThickness.Light);
        _view.Classes.Set("boldText", style.Thickness == TextThickness.Bold);
        _view.Classes.Set("shadowText", style.Edge == TextEdge.Shadow);
        _view.Classes.Set("edgeText", style.Edge == TextEdge.Dark);

        TextOptions.SetTextRenderingMode(_view, style.Smoothing switch
        {
            TextSmoothing.Automatic => TextRenderingMode.Unspecified,
            TextSmoothing.Pixels => TextRenderingMode.Alias,
            _ => TextRenderingMode.Antialias
        });

        TextOptions.SetTextHintingMode(_view, style.Smoothing switch
        {
            TextSmoothing.Automatic => TextHintingMode.Unspecified,
            TextSmoothing.Smooth => TextHintingMode.None,
            _ => TextHintingMode.Strong
        });

        TextOptions.SetBaselinePixelAlignment(_view, style.Smoothing switch
        {
            TextSmoothing.Automatic => BaselinePixelAlignment.Unspecified,
            TextSmoothing.Smooth => BaselinePixelAlignment.Unaligned,
            _ => BaselinePixelAlignment.Aligned
        });

        if (_textSize != (style.FontFamily, style.Thickness))
        {
            _textSize = (style.FontFamily, style.Thickness);

            if (style.FontFamily.Length == 0)
                _view.Resources.Remove(FontKey);
            else
                _view.Resources[FontKey] = new FontFamily($"{style.FontFamily}, Segoe UI, Inter");

            // Narrower letters would otherwise leave gaps. Everything measures again, because the containers in between still answer with their old size.
            foreach (Control control in _view.GetVisualDescendants().OfType<Control>())
            {
                (control as ISteadySize)?.Forget();
                control.InvalidateMeasure();
            }
        }

        _applied?.Invoke(_cards);
    }

    private void SetBrush(string key, string color, double opacity)
    {
        if (color == null)
            _view.Resources.Remove(key);
        else if (_view.Resources.TryGetValue(key, out object current) && current is SolidColorBrush brush)
            brush.Color = Color.Parse(color);
        else
            _view.Resources[key] = new SolidColorBrush(Color.Parse(color), opacity);
    }
}
