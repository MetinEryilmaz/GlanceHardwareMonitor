// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;
using LibreHardwareMonitor.Avalonia.UI.Services;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows the overlay on top of all programs. Clicks go through it to the program below.
/// </summary>
public sealed partial class OverlayWindow : Window
{
    /// <summary>
    /// The distance to the edges of the screen.
    /// </summary>
    private const double EdgeDistance = 12;

    private readonly OverlayViewModel _viewModel;
    private readonly Control _content;
    private readonly DispatcherTimer _topmostTimer;

    /// <summary>
    /// Creates a window for the XAML previewer.
    /// </summary>
    public OverlayWindow()
        : this(new OverlayViewModel(new()))
    {
    }

    /// <summary>
    /// Creates the window.
    /// </summary>
    /// <param name="viewModel">The overlay.</param>
    public OverlayWindow(OverlayViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        AvaloniaXamlLoader.Load(this);

        _content = this.FindControl<Control>("Body");

        // Some games put themselves on top again and again.
        _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _topmostTimer.Tick += (_, _) => NativeWindow.BringToTop(this);

        SizeChanged += (_, _) => Place();
        viewModel.PropertyChanged += OnViewModelChanged;
        Place();
    }

    /// <inheritdoc/>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        NativeWindow.MakePassive(this, true);
        Place();
        NativeWindow.BringToTop(this);
        _topmostTimer.Start();
    }

    /// <inheritdoc/>
    protected override void OnClosed(EventArgs e)
    {
        _topmostTimer.Stop();
        _viewModel.PropertyChanged -= OnViewModelChanged;

        base.OnClosed(e);
    }

    private void OnViewModelChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(OverlayViewModel.Game) or nameof(OverlayViewModel.Settings) or nameof(OverlayViewModel.Display))
            Place();
    }

    /// <summary>
    /// Moves the overlay to the chosen place on the chosen display. Without a choice that is the display with the game, or the main display.
    /// </summary>
    private void Place()
    {
        Screen gameScreen = _viewModel.Game.IsRunning
            ? Screens.ScreenFromPoint(new PixelPoint(_viewModel.Game.ScreenX, _viewModel.Game.ScreenY))
            : null;

        Screen screen = (_viewModel.Display is { } display ? Screens.ScreenFromPoint(new PixelPoint(display.X, display.Y)) : gameScreen) ??
                        Screens.Primary ??
                        Screens.All.FirstOrDefault();

        if (screen == null)
            return;

        // Games cover the taskbar. Without a game the overlay leaves it free.
        PixelRect area = screen.Equals(gameScreen) ? screen.Bounds : screen.WorkingArea;
        int distance = (int)(EdgeDistance * screen.Scaling);

        _content.MaxWidth = area.Width / screen.Scaling - 2 * EdgeDistance;

        double freeWidth = Math.Max(0, area.Width - 2 * distance - ClientSize.Width * screen.Scaling);
        double freeHeight = Math.Max(0, area.Height - 2 * distance - ClientSize.Height * screen.Scaling);

        PixelPoint position = new(area.X + distance + (int)(freeWidth * _viewModel.HorizontalPosition / 100),
            area.Y + distance + (int)(freeHeight * _viewModel.VerticalPosition / 100));

        if (Position != position)
            Position = position;
    }
}
