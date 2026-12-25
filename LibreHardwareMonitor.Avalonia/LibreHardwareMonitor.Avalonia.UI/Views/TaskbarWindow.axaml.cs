// SPDX-License-Identifier: MPL-2.0

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;
using LibreHardwareMonitor.Avalonia.UI.Services;

namespace LibreHardwareMonitor.Avalonia.UI.Views;

/// <summary>
/// Shows the taskbar display at the left end of the taskbar. Clicks go through it to the taskbar.
/// </summary>
public sealed partial class TaskbarWindow : Window
{
    private readonly TaskbarViewModel _viewModel;
    private readonly LayoutTransformControl _body;
    private readonly TaskbarGrid _numbers;
    private readonly DispatcherTimer _timer;
    private IDisposable _activeWindowWatcher;

    /// <summary>
    /// Creates a window for the XAML previewer.
    /// </summary>
    public TaskbarWindow()
        : this(new TaskbarViewModel(new()))
    {
    }

    /// <summary>
    /// Creates the window.
    /// </summary>
    /// <param name="viewModel">The taskbar display.</param>
    public TaskbarWindow(TaskbarViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        AvaloniaXamlLoader.Load(this);

        _body = this.FindControl<LayoutTransformControl>("Body");
        _numbers = this.FindControl<TaskbarGrid>("Numbers");

        // The taskbar can move, hide itself or disappear behind a fullscreen program without any message.
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += (_, _) => Follow();

        SizeChanged += (_, _) => Follow();
        viewModel.PropertyChanged += OnViewModelChanged;
    }

    /// <inheritdoc/>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        NativeWindow.MakePassive(this, true);
        Follow();

        // A click on the taskbar raises it above this window.
        _activeWindowWatcher = NativeWindow.WatchActiveWindow(() =>
        {
            Follow();
            DispatcherTimer.RunOnce(Follow, TimeSpan.FromMilliseconds(50));
        });

        _timer.Start();
    }

    /// <inheritdoc/>
    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        _activeWindowWatcher?.Dispose();
        _viewModel.PropertyChanged -= OnViewModelChanged;

        base.OnClosed(e);
    }

    private void OnViewModelChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TaskbarViewModel.Settings) or nameof(TaskbarViewModel.Display))
            Follow();
    }

    /// <summary>
    /// Stays on the taskbar and disappears together with it.
    /// </summary>
    private void Follow()
    {
        if (!IsVisible)
            return;

        PixelPoint? display = _viewModel.Display is { } chosen ? new PixelPoint(chosen.X, chosen.Y) : null;

        if (Taskbar.Find(display) is not { } taskbar)
        {
            _body.Opacity = 0;
            return;
        }

        double scaling = Screens.ScreenFromPoint(taskbar.Bounds.Center)?.Scaling ?? 1;
        double scale = _viewModel.Cards.Scale;

        // Very large numbers shrink to the height of the taskbar.
        if (_numbers.DesiredSize.Height > 0)
            scale = Math.Min(scale, taskbar.Bounds.Height / scaling / _numbers.DesiredSize.Height);

        if (_body.LayoutTransform is not ScaleTransform current || current.ScaleX != scale)
            _body.LayoutTransform = new ScaleTransform(scale, scale);

        _numbers.IsOnLightTaskbar = Taskbar.IsLight;

        int height = (int)Math.Round(ClientSize.Height * scaling);
        int room = Math.Max(0, taskbar.Bounds.Width - (int)Math.Ceiling(ClientSize.Width * scaling));
        int offset = Math.Min(room, (int)(_viewModel.Offset * scaling));
        PixelPoint position = new(taskbar.Bounds.X + offset, taskbar.Bounds.Y + (taskbar.Bounds.Height - height) / 2);

        if (Position != position)
            Position = position;

        _body.Opacity = taskbar.IsVisibleAt(new PixelPoint(position.X + 4, taskbar.Bounds.Center.Y)) ? 1 : 0;
        NativeWindow.BringToTop(this);
    }
}
