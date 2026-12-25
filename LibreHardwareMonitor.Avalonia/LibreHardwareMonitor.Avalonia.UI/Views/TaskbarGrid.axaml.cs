// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;
using LibreHardwareMonitor.Avalonia.UI.Services;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows the most important numbers in one or two very small rows.
/// </summary>
public sealed partial class TaskbarGrid : UserControl
{
    /// <summary>Defines the <see cref="IsOnLightTaskbar"/> property.</summary>
    public static readonly StyledProperty<bool> IsOnLightTaskbarProperty = AvaloniaProperty.Register<TaskbarGrid, bool>(nameof(IsOnLightTaskbar));

    /// <summary>Defines the <see cref="ColumnSpacing"/> property.</summary>
    public static readonly StyledProperty<double> ColumnSpacingProperty = AvaloniaProperty.Register<TaskbarGrid, double>(nameof(ColumnSpacing), 12);

    /// <summary>Defines the <see cref="TaskbarHeight"/> property.</summary>
    public static readonly StyledProperty<double> TaskbarHeightProperty = AvaloniaProperty.Register<TaskbarGrid, double>(nameof(TaskbarHeight), 48);

    /// <summary>Defines the <see cref="SeparatorMargin"/> property.</summary>
    public static readonly StyledProperty<Thickness> SeparatorMarginProperty = AvaloniaProperty.Register<TaskbarGrid, Thickness>(nameof(SeparatorMargin), new Thickness(-6, 3, 0, 3));

    /// <summary>
    /// The background on a light taskbar, unless the user chose another colour.
    /// </summary>
    private const string LightTaskbarBackground = "#1F2326";

    /// <summary>
    /// The space beside the numbers that belongs to their distance from the left edge.
    /// </summary>
    private const int OriginalSpace = 8;

    private const double RowHeight = 17;

    private readonly Border _shape;

    /// <summary>
    /// Loads the XAML.
    /// </summary>
    public TaskbarGrid()
    {
        AvaloniaXamlLoader.Load(this);
        _shape = this.FindControl<Border>("Shape");
        _ = new CardStyler(this, UpdateShape);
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

    /// <summary>Gets or sets the height of the taskbar. The display fills it.</summary>
    public double TaskbarHeight
    {
        get { return GetValue(TaskbarHeightProperty); }
        set { SetValue(TaskbarHeightProperty, value); }
    }

    /// <summary>Gets the size as a factor. Very large numbers shrink to the height of the taskbar.</summary>
    public double Scale { get; private set; } = 1;

    /// <summary>Gets how far the background reaches to the left of its original place. The numbers stay where they are.</summary>
    public double LeftExtension { get; private set; }

    /// <summary>Gets the place of the line between two columns.</summary>
    public Thickness SeparatorMargin
    {
        get { return GetValue(SeparatorMarginProperty); }
        private set { SetValue(SeparatorMarginProperty, value); }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ColumnSpacingProperty)
            SeparatorMargin = new Thickness(-Math.Round(ColumnSpacing / 2), 3, 0, 3);
        else if ((change.Property == IsOnLightTaskbarProperty || change.Property == TaskbarHeightProperty) && DataContext is PartCardsViewModel cards)
            UpdateShape(cards);
    }

    /// <summary>
    /// Puts the numbers in their place and draws the background that the user chose.
    /// </summary>
    private void UpdateShape(PartCardsViewModel cards)
    {
        if (_shape == null || cards.Settings is not TaskbarSettings settings || TaskbarHeight <= 0)
            return;

        IBrush background = settings.Background switch
        {
            TaskbarBackground.Solid => new SolidColorBrush(Color.Parse(settings.Style.GetBackgroundColor()), (100 - settings.Transparency) / 100.0),
            TaskbarBackground.Automatic when IsOnLightTaskbar => new SolidColorBrush(Color.Parse(settings.Style.BackgroundColor ?? LightTaskbarBackground)),
            _ => null
        };

        // The first row starts one pixel lower, which puts its digits into the middle.
        double height = (cards.HasTwoRows ? 2 : 1) * RowHeight + 1;
        Scale = Math.Min(cards.Scale, TaskbarHeight / height);

        // Neither the numbers nor their background leave the taskbar.
        double room = Math.Max(0, TaskbarHeight / Scale - height);
        double above = Math.Clamp(Math.Floor(room / 2 * Scale) / Scale - settings.VerticalOffset / Scale, 0, room);
        double top = background == null ? 0 : Math.Min(settings.BackgroundTop, above);
        double bottom = background == null ? 0 : Math.Min(settings.BackgroundBottom, room - above);

        LeftExtension = background == null ? 0 : settings.BackgroundLeft - OriginalSpace;
        Height = TaskbarHeight / Scale;

        // At the edge of the screen only the right corners are visible.
        double left = settings.Offset > LeftExtension * Scale ? settings.CornerRadius : 0;

        _shape.Background = background;
        _shape.CornerRadius = new CornerRadius(left, settings.CornerRadius, settings.CornerRadius, left);
        _shape.Margin = new Thickness(0, above - top, 0, 0);
        _shape.Padding = background == null ? new Thickness(4, 1, 4, 0) : new Thickness(settings.BackgroundLeft, top + 1, settings.BackgroundRight, bottom);
    }
}
