// SPDX-License-Identifier: MPL-2.0

using System.Collections;
using System.Diagnostics;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using LibreHardwareMonitor.Avalonia.Localization.Services;
using LibreHardwareMonitor.Avalonia.Monitoring.Services;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Services;
using LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;
using LibreHardwareMonitor.Avalonia.UI.MockData;
using LibreHardwareMonitor.Avalonia.UI.Services;
using LibreHardwareMonitor.Avalonia.UI.Views;
using AvaloniaApplication = Avalonia.Application;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.UI.Application;

/// <summary>
/// Creates the main window and starts sensor monitoring for the desktop application.
/// </summary>
public sealed partial class App : AvaloniaApplication, ISettingsDialogService, IAppSettingsService
{
    /// <summary>
    /// The JSON store for application settings.
    /// </summary>
    private readonly AppSettingsStore _settingsStore = new();

    /// <summary>
    /// The service that reads and changes the desktop sign-in entry.
    /// </summary>
    private readonly IAppStartupService _startupService = new AppStartupService();

    /// <summary>
    /// The active settings, including the current tree expansion states.
    /// </summary>
    private AppSettings _settings;

    /// <summary>
    /// The dictionary of localized strings merged into the application resources.
    /// </summary>
    private ResourceDictionary _localizedResources;

    /// <summary>
    /// The canonical name of the last culture applied at runtime.
    /// </summary>
    private string _currentCultureName;

    /// <summary>
    /// The sensor monitor for the desktop session.
    /// </summary>
    private SensorMonitor _monitor;

    /// <summary>
    /// The monitor for the app breakdown. It rests while no page shows the breakdown.
    /// </summary>
    private AppUsageMonitor _appUsageMonitor;

    /// <summary>
    /// The monitor that notices games and reads their frames per second.
    /// </summary>
    private GameMonitor _gameMonitor;

    /// <summary>
    /// The keys that show or hide the overlay.
    /// </summary>
    private GlobalShortcut _overlayShortcut;

    /// <summary>
    /// The keys that were last registered. A null value indicates that none were.
    /// </summary>
    private OverlayShortcut? _registeredShortcut;

    /// <summary>
    /// The overlay on the screen. A null value indicates that it is hidden.
    /// </summary>
    private OverlayWindow _overlayWindow;

    /// <summary>
    /// The widgets on the desktop. A null value indicates that they are hidden.
    /// </summary>
    private WidgetWindow _widgetWindow;

    /// <summary>
    /// The icon in the system tray. A null value indicates that the system has no reliable tray.
    /// </summary>
    private TrayMenu _trayMenu;

    /// <summary>
    /// Whether the main window was maximized when it was hidden in the system tray.
    /// </summary>
    private bool _wasMaximized;

    /// <summary>
    /// The lifetime that ends the application.
    /// </summary>
    private IClassicDesktopStyleApplicationLifetime _desktop;

    /// <summary>
    /// The taskbar display. A null value indicates that it is hidden.
    /// </summary>
    private TaskbarWindow _taskbarWindow;

    /// <summary>
    /// The main window that owns the settings dialog.
    /// </summary>
    private MainWindow _mainWindow;

    /// <summary>
    /// The view model for the hardware tree, sensor readings and monitoring status.
    /// </summary>
    private MainWindowViewModel _viewModel;

    /// <summary>
    /// The view model supplied to the current settings dialog.
    /// </summary>
    private SettingsWindowViewModel _settingsViewModel;

    /// <summary>
    /// The timer that schedules a deferred write of tree expansion states, overlay and widget preferences.
    /// </summary>
    private DispatcherTimer _settingsSaveTimer;

    /// <summary>
    /// Whether the tree expansion states, overlay or widget preferences have unsaved changes.
    /// </summary>
    private bool _hasUnsavedSettings;

    /// <summary>
    /// Gets or sets the claim to be the only running copy. A null value indicates that other copies are not noticed.
    /// </summary>
    public SingleInstance SingleInstance { get; set; }

    /// <summary>
    /// Loads the application XAML. Initializes the design resources in the preview.
    /// Applies the saved language and appearance at runtime.
    /// </summary>
    public override void Initialize()
    {
        // The application styles take their font sizes from this service while they load.
        Global.FontManager = Design.IsDesignMode ? new MockFontService() : new FontService();

        AvaloniaXamlLoader.Load(this);

        if (Design.IsDesignMode)
        {
            ApplyLanguage(AppCulture.DefaultName);

            RequestedThemeVariant = ThemeVariant.Dark;
        }
        else
        {
            _settings = _settingsStore.Load();

            ApplyLanguage(_settings.Language);
            ApplyAppearance(_settings);
        }
    }

    /// <summary>
    /// Creates the main window, applies settings and connects live sensor updates.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (!Design.IsDesignMode && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            LinuxStartupProcessPriority.Apply(desktop.Args);

            _viewModel = new MainWindowViewModel(_settings, this);

            _desktop = desktop;

            bool startMinimized = _settings.StartMinimized && desktop.Args?.Contains(AdministratorCopy.OpenArgument) != true;
            bool startInTray = startMinimized && KeepsRunningInTray;
            bool minimizeAfterOpening = startMinimized && OperatingSystem.IsLinux();

            _mainWindow = new MainWindow(_viewModel)
            {
                WindowState = startMinimized && !startInTray && !minimizeAfterOpening ? WindowState.Minimized : WindowState.Normal,
                ShowActivated = !startMinimized || startInTray
            };

            if (minimizeAfterOpening)
                _mainWindow.Opened += MinimizeOpenedWindow;

            // The lifetime opens its main window at the start. In the tray it only learns about the window afterwards.
            if (startInTray)
                Dispatcher.UIThread.Post(() => desktop.MainWindow = _mainWindow);
            else
                desktop.MainWindow = _mainWindow;

            // The overlay and the widgets are windows as well and must not keep the application open.
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;

            // Schedule a settings write when a tree node changes expansion state.
            _settingsSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _settingsSaveTimer.Tick += (_, _) => SaveChangedSettings();
            _viewModel.ExpansionChanged += RememberExpansion;

            _monitor = new SensorMonitor(_settings.ToSensorMonitorOptions());
            _monitor.SnapshotAvailable += snapshot => Dispatcher.UIThread.Post(() => _viewModel.Apply(snapshot));
            _monitor.ErrorOccurred += message => Dispatcher.UIThread.Post(() => _viewModel.ShowError(message));

            _viewModel.MinMaxResetRequested += _monitor.RequestMinMaxReset;

            _appUsageMonitor = new AppUsageMonitor();
            _appUsageMonitor.SnapshotAvailable += snapshot => Dispatcher.UIThread.Post(() => _viewModel.Apply(snapshot));

            _gameMonitor = new GameMonitor();
            _gameMonitor.SnapshotAvailable += snapshot => Dispatcher.UIThread.Post(() => _viewModel.Apply(snapshot));

            _overlayShortcut = new GlobalShortcut();
            _overlayShortcut.Pressed += () => Dispatcher.UIThread.Post(_viewModel.Overlay.Toggle);

            _mainWindow.Screens.Changed += (_, _) => UpdateDisplays();
            UpdateDisplays();

            _viewModel.Overlay.SettingsChanged += RememberCardSettings;
            _viewModel.Widgets.SettingsChanged += RememberCardSettings;
            _viewModel.Taskbar.SettingsChanged += RememberCardSettings;
            _viewModel.Themes.Picked += UseTheme;
            _viewModel.Overlay.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(OverlayViewModel.IsOpen))
                    UpdateOverlay();
            };

            _viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(MainWindowViewModel.Page))
                    return;

                _viewModel.Taskbar.IsBlockedByIcons = Taskbar.HasIconsAtLeft;
                UpdateAppUsageActivity();
            };

            _viewModel.AdministratorRequested += RestartAsAdministratorAsync;

            _mainWindow.Closing += HideInsteadOfClosing;
            _mainWindow.PropertyChanged += (_, e) =>
            {
                if (e.Property == Window.WindowStateProperty || e.Property == Window.IsVisibleProperty)
                    UpdateWindowActivity();
            };

            if (TrayMenu.IsSupported)
            {
                _trayMenu = new TrayMenu(this, _mainWindow.Icon, _viewModel, ShowMainWindow, () => desktop.Shutdown())
                {
                    IsVisible = _settings.KeepInTray
                };
            }

            desktop.Exit += OnDesktopExit;

            _monitor.Start();
            _appUsageMonitor.Start();
            _gameMonitor.Start();
            UpdateWindowActivity();
            UpdateOverlayShortcut();
            UpdateWidgets();
            UpdateTaskbar();

            ListenToOtherCopies();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Gets whether the application goes on without its main window.
    /// </summary>
    private bool KeepsRunningInTray => _settings.KeepInTray && TrayMenu.IsSupported;

    /// <summary>
    /// Shows the main window whenever the user starts the application a second time.
    /// </summary>
    private void ListenToOtherCopies() => SingleInstance?.Listen(() => Dispatcher.UIThread.Post(ShowMainWindow));

    /// <summary>
    /// Hides the main window in the system tray, so that the overlay, the widgets and the taskbar display stay open.
    /// </summary>
    /// <param name="sender">The main window.</param>
    /// <param name="e">The event data.</param>
    private void HideInsteadOfClosing(object sender, WindowClosingEventArgs e)
    {
        // Windows and the exit command really close the window.
        if (!KeepsRunningInTray || e.CloseReason != WindowCloseReason.WindowClosing)
            return;

        e.Cancel = true;

        // An open settings dialog needs its owner.
        if (_settingsViewModel != null)
            return;

        // The window opens again at the same place.
        _wasMaximized = _mainWindow.WindowState == WindowState.Maximized;
        _mainWindow.WindowStartupLocation = WindowStartupLocation.Manual;
        _mainWindow.Hide();
    }

    /// <summary>
    /// Replaces this copy by one with administrator rights. Goes on if the user declines.
    /// </summary>
    private async Task RestartAsAdministratorAsync()
    {
        // The new copy would only show this window as long as this one answers.
        SingleInstance?.StopListening();

        if (await Task.Run(AdministratorCopy.TryStart))
            _desktop.Shutdown();
        else
            ListenToOtherCopies();
    }

    /// <summary>
    /// Brings the main window to the front, even if it is hidden or minimized.
    /// </summary>
    private void ShowMainWindow()
    {
        if (!_mainWindow.IsVisible)
        {
            _mainWindow.Show();

            // A hidden window forgets that it was maximized.
            if (_wasMaximized)
                NativeWindow.Maximize(_mainWindow);
        }

        NativeWindow.Restore(_mainWindow);
        _mainWindow.Activate();
    }

    /// <summary>
    /// Lets the pages rest while nobody can see the main window.
    /// </summary>
    private void UpdateWindowActivity()
    {
        _viewModel.IsWindowShown = _mainWindow.IsVisible && _mainWindow.WindowState != WindowState.Minimized;
        UpdateAppUsageActivity();
    }

    /// <summary>
    /// Measures the apps only while a page that shows them is on screen.
    /// </summary>
    private void UpdateAppUsageActivity()
    {
        _appUsageMonitor.IsActive = _viewModel.NeedsAppUsage ||
                                    _viewModel.Overlay.NeedsAppUsage ||
                                    _viewModel.Widgets.NeedsAppUsage;
    }

    /// <summary>
    /// Offers the connected displays for the overlay and the taskbar display.
    /// </summary>
    private void UpdateDisplays()
    {
        OverlayDisplay[] displays = _mainWindow.Screens.All
            .Select(screen => new OverlayDisplay(screen.DisplayName ?? string.Empty, screen.Bounds.X, screen.Bounds.Y, screen.Bounds.Width, screen.Bounds.Height))
            .OrderBy(display => display.X)
            .ThenBy(display => display.Y)
            .ToArray();

        _viewModel.Overlay.SetDisplays(displays);
        _viewModel.Taskbar.SetDisplays(displays);
    }

    /// <summary>
    /// Shows or hides the overlay window and measures only what it needs.
    /// </summary>
    private void UpdateOverlay()
    {
        if (_viewModel.Overlay.IsOpen && _overlayWindow == null)
        {
            _overlayWindow = new OverlayWindow(_viewModel.Overlay);
            _overlayWindow.Show();
        }
        else if (!_viewModel.Overlay.IsOpen && _overlayWindow != null)
        {
            _overlayWindow.Close();
            _overlayWindow = null;
        }

        _gameMonitor.CountFrames = _viewModel.Overlay.NeedsFrames;
        UpdateAppUsageActivity();
    }

    /// <summary>
    /// Shows or hides the widgets and measures only what they need.
    /// </summary>
    private void UpdateWidgets()
    {
        if (_viewModel.Widgets.IsOpen && _widgetWindow == null)
        {
            _widgetWindow = new WidgetWindow(_viewModel.Widgets);
            _widgetWindow.Show();
        }
        else if (!_viewModel.Widgets.IsOpen && _widgetWindow != null)
        {
            _widgetWindow.Close();
            _widgetWindow = null;
        }

        UpdateAppUsageActivity();
    }

    /// <summary>
    /// Shows or hides the taskbar display.
    /// </summary>
    private void UpdateTaskbar()
    {
        if (_viewModel.Taskbar.IsOpen && _taskbarWindow == null)
        {
            _taskbarWindow = new TaskbarWindow(_viewModel.Taskbar);
            _taskbarWindow.Show();
        }
        else if (!_viewModel.Taskbar.IsOpen && _taskbarWindow != null)
        {
            _taskbarWindow.Close();
            _taskbarWindow = null;
        }
    }

    /// <summary>
    /// Listens for the keys from the overlay preferences.
    /// </summary>
    private void UpdateOverlayShortcut()
    {
        if (_registeredShortcut == _settings.Overlay.Shortcut)
            return;

        _registeredShortcut = _settings.Overlay.Shortcut;
        _viewModel.Overlay.IsShortcutTaken = !_overlayShortcut.Register(_settings.Overlay.Shortcut);
    }

    /// <summary>
    /// Uses changed overlay and widget preferences and restarts the timer for saving them.
    /// </summary>
    private void RememberCardSettings()
    {
        _settings = _settings with { Overlay = _viewModel.Overlay.Settings, Widgets = _viewModel.Widgets.Settings, Taskbar = _viewModel.Taskbar.Settings };
        _hasUnsavedSettings = true;

        UpdateOverlay();
        UpdateOverlayShortcut();
        UpdateWidgets();
        UpdateTaskbar();

        _settingsSaveTimer.Stop();
        _settingsSaveTimer.Start();
    }

    /// <summary>
    /// Unsubscribes the opening handler and minimizes the window.
    /// </summary>
    /// <param name="sender">The window that opened.</param>
    /// <param name="e">The event data.</param>
    private static void MinimizeOpenedWindow(object sender, EventArgs e)
    {
        var window = (Window)sender;
        window.Opened -= MinimizeOpenedWindow;
        window.WindowState = WindowState.Minimized;
    }

    /// <summary>
    /// Waits for the sensor monitor to close its session and saves pending tree expansion states.
    /// </summary>
    /// <param name="sender">The desktop application lifetime.</param>
    /// <param name="e">The desktop exit event data.</param>
    private void OnDesktopExit(object sender, ControlledApplicationLifetimeExitEventArgs e)
    {
        SingleInstance?.StopListening();

        try
        {
            _overlayShortcut.Dispose();
            _gameMonitor.DisposeAsync().AsTask().GetAwaiter().GetResult();
            _appUsageMonitor.DisposeAsync().AsTask().GetAwaiter().GetResult();
            _monitor.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            Trace.TraceError("Could not close the sensor monitor: {0}", exception);
        }

        SaveChangedSettings();
    }

    /// <inheritdoc/>
    async Task ISettingsDialogService.ShowAsync()
    {
        bool isStartupSupported = _startupService.IsSupported;

        if (isStartupSupported)
        {
            try
            {
                StartupRegistration registration = _startupService.GetRegistration();

                _settings = _settings with
                {
                    StartAtLogin = registration.IsEnabled,
                    StartAsAdministrator = registration.IsEnabled ? registration.IsElevated : _settings.StartAsAdministrator,
                    StartupPriority = registration.Priority ?? _settings.StartupPriority
                };
            }
            catch (Exception exception)
            {
                isStartupSupported = false;
                Trace.TraceError("Could not read the desktop sign-in entry: {0}", exception);
            }
        }

        _settingsViewModel = new SettingsWindowViewModel(_settings, Global.FontManager, this, isStartupSupported);

        try
        {
            await new SettingsWindow(_settingsViewModel).ShowDialog(_mainWindow);
        }
        finally
        {
            _settingsViewModel = null;
        }
    }

    /// <inheritdoc/>
    async Task IAppSettingsService.ApplyAsync(AppSettings updatedSettings)
    {
        var previousMonitorOptions = _settings.ToSensorMonitorOptions();
        var updatedMonitorOptions = updatedSettings.ToSensorMonitorOptions();

        // Save changed options for the next launch when the polling task has stopped.
        bool monitorOptionsApplied = previousMonitorOptions != updatedMonitorOptions &&
                                     await _monitor.TryApplyOptionsAsync(updatedMonitorOptions);

        updatedSettings = WithCurrentState(updatedSettings);

        bool startupEnabledChanged = updatedSettings.StartAtLogin != _settings.StartAtLogin ||
                                     (updatedSettings.StartAtLogin && updatedSettings.StartAsAdministrator != _settings.StartAsAdministrator);
        bool startupPriorityChanged = updatedSettings.StartAtLogin && updatedSettings.StartupPriority != _settings.StartupPriority;
        bool settingsSaved = false;

        try
        {
            _settingsStore.Save(updatedSettings);
            settingsSaved = true;

            // Windows may ask the user for administrator rights. The overlay and the widgets go on meanwhile.
            if (startupEnabledChanged)
                await Task.Run(() => _startupService.SetEnabled(updatedSettings.StartAtLogin, updatedSettings.StartupPriority, updatedSettings.StartAsAdministrator));
            else if (startupPriorityChanged)
                await Task.Run(() => _startupService.UpdatePriority(updatedSettings.StartupPriority));
        }
        catch (Exception applyError) when (settingsSaved || monitorOptionsApplied)
        {
            List<Exception> errors = [applyError];

            // Restore the previous settings if changing the sign-in entry failed.
            if (settingsSaved)
            {
                try
                {
                    _settingsStore.Save(_settings);
                }
                catch (Exception restoreError)
                {
                    errors.Add(restoreError);
                }
            }

            // Restore the previous monitor options if they were applied.
            if (monitorOptionsApplied)
            {
                try
                {
                    await _monitor.TryApplyOptionsAsync(previousMonitorOptions);
                }
                catch (Exception restoreError)
                {
                    errors.Add(restoreError);
                }
            }

            if (errors.Count > 1)
                throw new AggregateException(errors);

            throw;
        }

        // The user can move the overlay and the widgets while Windows asks for administrator rights.
        _settings = WithCurrentState(updatedSettings);
        _hasUnsavedSettings = startupEnabledChanged || startupPriorityChanged;
        SaveChangedSettings();

        ApplyLanguage(_settings.Language);
        ApplyAppearance(_settings);
        _viewModel.ApplySettings(_settings);

        if (_trayMenu != null)
            _trayMenu.IsVisible = _settings.KeepInTray;
    }

    /// <summary>
    /// Adds the current tree state, overlay, widget and taskbar display preferences, which the settings dialog does not edit.
    /// </summary>
    /// <param name="settings">The settings from the dialog.</param>
    /// <returns>The complete settings.</returns>
    private AppSettings WithCurrentState(AppSettings settings) => settings with
    {
        ExpandedNodes = _settings.ExpandedNodes,
        Overlay = _settings.Overlay,
        Widgets = _settings.Widgets,
        Taskbar = _settings.Taskbar
    };

    /// <summary>
    /// Sets the application culture when it changes.
    /// Notifies the active view models of the language change.
    /// </summary>
    /// <param name="language">The requested culture name. Unsupported values select the default culture.</param>
    private void ApplyLanguage(string language)
    {
        string cultureName = AppCulture.Normalize(language);

        if (_currentCultureName == cultureName)
            return;

        AppCulture.SetCurrent(cultureName);
        UpdateLocalizedResources(cultureName);
        _currentCultureName = cultureName;

        _viewModel?.RefreshLocalization();
        _settingsViewModel?.RefreshLocalization();
        _trayMenu?.RefreshLocalization();
    }

    /// <summary>
    /// Replaces the localized resource dictionary with the default strings and the requested translations.
    /// </summary>
    /// <param name="cultureName">The name of the culture to load.</param>
    private void UpdateLocalizedResources(string cultureName)
    {
        ResourceDictionary translations = new();
        CopyTranslations(translations, AppCulture.DefaultName);

        if (cultureName != AppCulture.DefaultName)
            CopyTranslations(translations, cultureName);

        if (_localizedResources != null)
            Resources.MergedDictionaries.Remove(_localizedResources);

        Resources.MergedDictionaries.Add(translations);
        _localizedResources = translations;
    }

    /// <summary>
    /// Assigns the string resources for a culture to the target dictionary.
    /// </summary>
    /// <param name="translations">The dictionary to populate. Matching keys are overwritten.</param>
    /// <param name="cultureName">The name of the culture to load.</param>
    private static void CopyTranslations(ResourceDictionary translations, string cultureName)
    {
        CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);

        // Copy each string entry from the culture's resource set into the dictionary.
        foreach (DictionaryEntry resource in LanguageResources.ResourceManager.GetResourceSet(culture, true, true))
        {
            if (resource.Value is string text)
                translations[resource.Key] = text;
        }
    }

    /// <summary>
    /// Applies the theme and font preferences.
    /// </summary>
    /// <param name="settings">The settings that supply the appearance preferences.</param>
    private void ApplyAppearance(AppSettings settings)
    {
        RequestedThemeVariant = ThemeVariants.Get(settings.Theme);

        Global.FontManager.GlobalFontFamily = settings.FontFamily;
        Global.FontManager.GlobalFontSize = settings.FontSize;
    }

    /// <summary>
    /// Shows and saves the theme that the user picked.
    /// </summary>
    /// <param name="theme">The theme.</param>
    private void UseTheme(AppTheme theme)
    {
        _settings = _settings with { Theme = theme };
        ApplyAppearance(_settings);

        _hasUnsavedSettings = true;
        _settingsSaveTimer.Stop();
        _settingsSaveTimer.Start();
    }

    /// <summary>
    /// Records a node's expansion state. Restarts the timer for saving the settings.
    /// </summary>
    /// <param name="nodeId">The identifier of the changed node.</param>
    /// <param name="isExpanded">Whether the node is expanded.</param>
    private void RememberExpansion(string nodeId, bool isExpanded)
    {
        _settings.ExpandedNodes[nodeId] = isExpanded;
        _hasUnsavedSettings = true;

        _settingsSaveTimer.Stop();
        _settingsSaveTimer.Start();
    }

    /// <summary>
    /// Stops the save timer. Writes the settings if they contain unsaved changes.
    /// Logs file access errors.
    /// </summary>
    private void SaveChangedSettings()
    {
        _settingsSaveTimer.Stop();

        if (!_hasUnsavedSettings)
            return;

        try
        {
            _settingsStore.Save(_settings);
            _hasUnsavedSettings = false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError("Could not save the settings: {0}", exception);
        }
    }
}
