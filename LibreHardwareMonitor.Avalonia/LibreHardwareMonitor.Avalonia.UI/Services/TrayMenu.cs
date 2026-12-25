// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// The icon next to the clock. It keeps the application reachable while the main window is hidden.
/// </summary>
internal sealed class TrayMenu
{
    private readonly TrayIcon _icon;
    private readonly NativeMenuItem _open = new();
    private readonly NativeMenuItem _exit = new();
    private readonly List<(NativeMenuItem Item, CardSurfaceViewModel Surface, Func<string> GetName)> _surfaces = [];

    /// <summary>
    /// Creates the hidden icon.
    /// </summary>
    /// <param name="application">The application that owns the icon.</param>
    /// <param name="image">The picture.</param>
    /// <param name="viewModel">The overlay, the widgets and the taskbar display.</param>
    /// <param name="open">Shows the main window.</param>
    /// <param name="exit">Ends the application.</param>
    public TrayMenu(global::Avalonia.Application application, WindowIcon image, MainWindowViewModel viewModel, Action open, Action exit)
    {
        _open.Click += (_, _) => open();
        _exit.Click += (_, _) => exit();

        NativeMenu menu = new();
        menu.Items.Add(_open);
        menu.Items.Add(new NativeMenuItemSeparator());

        AddSurface(menu, viewModel.Overlay, () => LanguageResources.NavOverlay);
        AddSurface(menu, viewModel.Widgets, () => LanguageResources.NavWidgets);

        if (viewModel.Taskbar.IsSupported)
            AddSurface(menu, viewModel.Taskbar, () => LanguageResources.NavTaskbar);

        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(_exit);

        _icon = new TrayIcon { Icon = image, Menu = menu, IsVisible = false };
        _icon.Clicked += (_, _) => open();

        RefreshLocalization();

        // The application removes the icon when it ends.
        TrayIcon.SetIcons(application, [_icon]);
    }

    /// <summary>Gets whether the application can count on an icon next to the clock. Some Linux desktops show none.</summary>
    public static bool IsSupported => OperatingSystem.IsWindows();

    /// <summary>Gets or sets whether the icon is shown.</summary>
    public bool IsVisible
    {
        get { return _icon.IsVisible; }
        set { _icon.IsVisible = value; }
    }

    /// <summary>
    /// Writes the texts in the current language.
    /// </summary>
    public void RefreshLocalization()
    {
        _icon.ToolTipText = LanguageResources.ApplicationTitle;
        _open.Header = LanguageResources.TrayOpen;
        _exit.Header = LanguageResources.TrayExit;

        foreach ((NativeMenuItem item, _, Func<string> getName) in _surfaces)
            item.Header = getName();
    }

    private void AddSurface(NativeMenu menu, CardSurfaceViewModel surface, Func<string> getName)
    {
        NativeMenuItem item = new() { ToggleType = MenuItemToggleType.CheckBox, IsChecked = surface.IsOpen };

        item.Click += (_, _) => surface.Toggle();

        surface.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CardSurfaceViewModel.IsOpen))
                item.IsChecked = surface.IsOpen;
        };

        _surfaces.Add((item, surface, getName));
        menu.Items.Add(item);
    }
}
