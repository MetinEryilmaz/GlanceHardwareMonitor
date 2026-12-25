// SPDX-License-Identifier: MPL-2.0

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;
using LibreHardwareMonitor.Avalonia.UI.Services;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows the widgets on the desktop. The user can drag them to another place.
/// </summary>
public sealed partial class WidgetWindow : Window
{
    /// <summary>
    /// The distance to the edges of the screen until the user drags the widgets.
    /// </summary>
    private const double EdgeDistance = 32;

    private readonly WidgetsViewModel _viewModel;
    private readonly DispatcherTimer _orderTimer;
    private IDisposable _activeWindowWatcher;

    /// <summary>
    /// The pointer in screen pixels minus the place of the window while the user drags it.
    /// </summary>
    private PixelPoint? _dragOffset;

    private bool _wasDragged;

    /// <summary>
    /// Creates a window for the XAML previewer.
    /// </summary>
    public WidgetWindow()
        : this(new WidgetsViewModel(new()))
    {
    }

    /// <summary>
    /// Creates the window.
    /// </summary>
    /// <param name="viewModel">The widgets.</param>
    public WidgetWindow(WidgetsViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        AvaloniaXamlLoader.Load(this);

        // Other programs can push themselves between the desktop and the widgets.
        _orderTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _orderTimer.Tick += (_, _) => UpdateOrder();

        SizeChanged += (_, _) => Place();
        viewModel.PropertyChanged += OnViewModelChanged;
        Place();
    }

    /// <inheritdoc/>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        NativeWindow.MakePassive(this, false);
        Place();
        UpdateOrder();

        // Showing the desktop activates it and raises it above the widgets.
        _activeWindowWatcher = NativeWindow.WatchActiveWindow(() =>
        {
            UpdateOrder();
            DispatcherTimer.RunOnce(UpdateOrder, TimeSpan.FromMilliseconds(250));
        });

        _orderTimer.Start();
    }

    /// <inheritdoc/>
    protected override void OnClosed(EventArgs e)
    {
        _orderTimer.Stop();
        _activeWindowWatcher?.Dispose();
        _viewModel.PropertyChanged -= OnViewModelChanged;

        base.OnClosed(e);
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        PixelPoint pointer = this.PointToScreen(e.GetPosition(this));
        _dragOffset = new PixelPoint(pointer.X - Position.X, pointer.Y - Position.Y);
        _wasDragged = false;
        e.Pointer.Capture(this);
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        if (_dragOffset is not { } offset)
            return;

        PixelPoint pointer = this.PointToScreen(e.GetPosition(this));
        PixelPoint position = new(pointer.X - offset.X, pointer.Y - offset.Y);

        if (position == Position)
            return;

        Position = position;
        _wasDragged = true;
    }

    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        if (_dragOffset == null)
            return;

        _dragOffset = null;

        if (_wasDragged)
            RememberPosition();
    }

    private void OnViewModelChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(WidgetsViewModel.Settings))
            return;

        Place();

        // The binding for windows that stay above others follows after this notification.
        Dispatcher.UIThread.Post(UpdateOrder);
    }

    /// <summary>
    /// Keeps the widgets behind all windows, or above them if the user prefers that.
    /// </summary>
    private void UpdateOrder()
    {
        if (!IsVisible)
            return;

        if (_viewModel.KeepAbove)
            NativeWindow.BringToTop(this);
        else
            NativeWindow.PlaceOnDesktop(this);
    }

    /// <summary>
    /// Stores the corner that is nearest to a corner of the screen, so that the widgets grow away from the edge.
    /// </summary>
    private void RememberPosition()
    {
        PixelSize size = PixelSize.FromSize(ClientSize, RenderScaling);
        PixelPoint center = new(Position.X + size.Width / 2, Position.Y + size.Height / 2);
        Screen screen = Screens.ScreenFromPoint(center) ?? Screens.ScreenFromWindow(this) ?? Screens.Primary;

        if (screen == null)
            return;

        PixelPoint position = KeepInside(Position, size, screen);
        center = new PixelPoint(position.X + size.Width / 2, position.Y + size.Height / 2);
        bool fromRight = center.X > screen.WorkingArea.Center.X;
        bool fromBottom = center.Y > screen.WorkingArea.Center.Y;

        _viewModel.MoveTo(new WidgetPosition(fromRight ? position.X + size.Width : position.X,
            fromBottom ? position.Y + size.Height : position.Y,
            fromRight,
            fromBottom));
    }

    /// <summary>
    /// Moves the widgets to the remembered place, or to the upper right corner if there is none or if its screen is gone.
    /// </summary>
    private void Place()
    {
        if (_dragOffset != null)
            return;

        WidgetPosition corner = _viewModel.Settings.Position;

        // The right and the lower edge are one pixel outside.
        Screen screen = corner == null
            ? null
            : Screens.ScreenFromPoint(new PixelPoint(corner.X - (corner.FromRight ? 1 : 0), corner.Y - (corner.FromBottom ? 1 : 0)));

        if (screen == null)
        {
            screen = Screens.Primary ?? Screens.All.FirstOrDefault();

            if (screen == null)
                return;

            int distance = (int)(EdgeDistance * screen.Scaling);
            corner = new WidgetPosition(screen.WorkingArea.Right - distance, screen.WorkingArea.Y + distance, true, false);
        }

        PixelSize size = PixelSize.FromSize(ClientSize, screen.Scaling);
        PixelPoint position = KeepInside(new PixelPoint(corner.FromRight ? corner.X - size.Width : corner.X, corner.FromBottom ? corner.Y - size.Height : corner.Y), size, screen);

        if (Position != position)
            Position = position;
    }

    private static PixelPoint KeepInside(PixelPoint position, PixelSize size, Screen screen)
    {
        PixelRect area = screen.WorkingArea;

        return new PixelPoint(Math.Clamp(position.X, area.X, Math.Max(area.X, area.Right - size.Width)),
            Math.Clamp(position.Y, area.Y, Math.Max(area.Y, area.Bottom - size.Height)));
    }
}
