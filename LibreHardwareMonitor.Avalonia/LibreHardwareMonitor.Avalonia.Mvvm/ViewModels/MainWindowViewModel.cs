// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreHardwareMonitor.Avalonia.Localization.Services;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Services;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// Holds the current sensor tree and monitoring status for the main window.
/// </summary>
public sealed class MainWindowViewModel : ObservableObject
{
    /// <summary>
    /// The reconciler for applying snapshots to the sensor tree.
    /// </summary>
    private readonly SensorTreeReconciler _tree;

    /// <summary>
    /// The readings of the last minute for the overlay, the widgets and the taskbar display.
    /// </summary>
    private readonly PartReadings _readings = new();

    /// <summary>
    /// The service that opens the settings dialog.
    /// </summary>
    private readonly ISettingsDialogService _settingsDialogService;

    /// <summary>
    /// The most recent sensor snapshot supplied to <see cref="Apply"/>.
    /// </summary>
    private SensorTreeSnapshot _latestSnapshot;

    /// <summary>
    /// The recorded monitoring error. A null value indicates that no error is recorded.
    /// </summary>
    private string _monitoringError;

    private string _status = LanguageResources.StatusSearching;

    private AppPage _page;
    private AppUsageSnapshot _latestUsage;
    private bool _isWindowShown = true;
    private int _missingTemperatures;

    private bool _showValueColumn;
    private bool _showMinColumn;
    private bool _showMaxColumn;

    /// <summary>
    /// Initializes the sensor tree and window preferences.
    /// </summary>
    /// <param name="settings">The initial preferences. A null value selects the defaults.</param>
    /// <param name="settingsDialogService">The service that opens the settings dialog. A null value disables the settings command.</param>
    public MainWindowViewModel(AppSettings settings = null, ISettingsDialogService settingsDialogService = null)
    {
        settings ??= new AppSettings();

        _settingsDialogService = settingsDialogService;

        OpenSettingsCommand = new AsyncRelayCommand(OpenSettingsAsync, CanOpenSettings);

        _tree = new SensorTreeReconciler(settings.ExpandedNodes);
        _tree.ExpansionChanged += (identifier, isExpanded) => ExpansionChanged?.Invoke(identifier, isExpanded);

        NavigateCommand = new RelayCommand<AppPage>(page => Page = page);
        ResetMinMaxCommand = new RelayCommand(() => MinMaxResetRequested?.Invoke());
        RestartAsAdministratorCommand = new AsyncRelayCommand(() => AdministratorRequested?.Invoke() ?? Task.CompletedTask);

        Overlay = new OverlayViewModel(settings.Overlay, _readings);
        Widgets = new WidgetsViewModel(settings.Widgets, _readings);
        Taskbar = new TaskbarViewModel(settings.Taskbar, _readings);

        CardSurfaceViewModel[] surfaces = [Overlay, Widgets, Taskbar];

        foreach (CardSurfaceViewModel surface in surfaces)
        {
            surface.StyleShared += style =>
            {
                foreach (CardSurfaceViewModel other in surfaces.Where(item => item != surface))
                    other.Style = style;
            };
        }

        Themes = new ThemesViewModel(settings.Theme);
        Themes.Picked += UseColors;

        ApplySettings(settings);
    }

    /// <summary>
    /// Occurs when the minimum and maximum readings should start over.
    /// </summary>
    public event Action MinMaxResetRequested;

    /// <summary>
    /// Occurs when the application should start again with administrator rights.
    /// </summary>
    public event Func<Task> AdministratorRequested;

    /// <summary>
    /// Gets the cards of the dashboard.
    /// </summary>
    public DashboardViewModel Dashboard { get; } = new();

    /// <summary>
    /// Gets the overlay and its settings.
    /// </summary>
    public OverlayViewModel Overlay { get; }

    /// <summary>
    /// Gets the widgets and their settings.
    /// </summary>
    public WidgetsViewModel Widgets { get; }

    /// <summary>
    /// Gets the taskbar display and its settings.
    /// </summary>
    public TaskbarViewModel Taskbar { get; }

    /// <summary>
    /// Gets the choice of a theme.
    /// </summary>
    public ThemesViewModel Themes { get; }

    /// <summary>
    /// Gets the largest app groups for the dashboard.
    /// </summary>
    public AppUsageViewModel DashboardApps { get; } = new(7);

    /// <summary>
    /// Gets the complete app breakdown.
    /// </summary>
    public AppUsageViewModel AllApps { get; } = new();

    /// <summary>
    /// Gets the command that opens a page.
    /// </summary>
    public IRelayCommand<AppPage> NavigateCommand { get; }

    /// <summary>
    /// Gets the command that restarts the minimum and maximum readings.
    /// </summary>
    public IRelayCommand ResetMinMaxCommand { get; }

    /// <summary>
    /// Gets the command that starts the application again with administrator rights.
    /// </summary>
    public IAsyncRelayCommand RestartAsAdministratorCommand { get; }

    /// <summary>
    /// Gets the version number of the application. The part behind the plus sign only names the source code.
    /// </summary>
    public string ApplicationVersion { get; } = typeof(MainWindowViewModel).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0];

    /// <summary>
    /// Gets whether the application can start again with administrator rights. This is known right at the start, before the first readings.
    /// </summary>
    public bool CanRestartAsAdministrator => OperatingSystem.IsWindows() && !Environment.IsPrivilegedProcess;

    /// <summary>
    /// Gets whether the processor temperature is missing because Windows only allows it with administrator rights.
    /// </summary>
    public bool NeedsAdministrator => IsProcessorTemperatureMissing && !Environment.IsPrivilegedProcess;

    /// <summary>
    /// Gets whether the processor temperature is missing even with administrator rights.
    /// </summary>
    public bool IsSensorDriverMissing => IsProcessorTemperatureMissing && Environment.IsPrivilegedProcess;

    /// <summary>
    /// Gets or sets whether the main window is on the screen. Its pages rest while it is hidden or minimized.
    /// </summary>
    public bool IsWindowShown
    {
        get { return _isWindowShown; }
        set
        {
            if (SetProperty(ref _isWindowShown, value))
                UpdatePage();
        }
    }

    /// <summary>
    /// Gets the open page.
    /// </summary>
    public AppPage Page
    {
        get { return _page; }
        private set
        {
            if (!SetProperty(ref _page, value))
                return;

            // Pages rest while they are hidden, so the new page first catches up.
            UpdatePage();

            OnPropertyChanged(nameof(IsDashboardPage));
            OnPropertyChanged(nameof(IsAppsPage));
            OnPropertyChanged(nameof(IsSensorsPage));
            OnPropertyChanged(nameof(IsOverlayPage));
            OnPropertyChanged(nameof(IsWidgetsPage));
            OnPropertyChanged(nameof(IsTaskbarPage));
            OnPropertyChanged(nameof(IsThemesPage));
        }
    }

    /// <summary>Gets whether the dashboard is open.</summary>
    public bool IsDashboardPage => Page == AppPage.Dashboard;

    /// <summary>Gets whether the app breakdown is open.</summary>
    public bool IsAppsPage => Page == AppPage.Apps;

    /// <summary>Gets whether the sensor tree is open.</summary>
    public bool IsSensorsPage => Page == AppPage.Sensors;

    /// <summary>Gets whether the settings of the overlay are open.</summary>
    public bool IsOverlayPage => Page == AppPage.Overlay;

    /// <summary>Gets whether the widgets page is open.</summary>
    public bool IsWidgetsPage => Page == AppPage.Widgets;

    /// <summary>Gets whether the page of the taskbar display is open.</summary>
    public bool IsTaskbarPage => Page == AppPage.Taskbar;

    /// <summary>Gets whether the choice of a theme is open.</summary>
    public bool IsThemesPage => Page == AppPage.Themes;

    /// <summary>Gets whether the open page shows the running apps.</summary>
    public bool NeedsAppUsage => IsWindowShown && (IsDashboardPage || IsAppsPage);

    /// <summary>Gets whether monitoring stopped with an error.</summary>
    public bool HasError => _monitoringError != null;

    /// <summary>
    /// Occurs when a tracked node changes its expansion state.
    /// </summary>
    public event Action<string, bool> ExpansionChanged;

    /// <summary>
    /// Gets the root nodes of the sensor tree.
    /// </summary>
    public ObservableCollection<SensorTreeNodeViewModel> Hardware { get; } = new();

    /// <summary>
    /// Gets the command that opens the settings dialog.
    /// </summary>
    public IAsyncRelayCommand OpenSettingsCommand { get; }

    /// <summary>
    /// Gets the localized sensor name column header.
    /// </summary>
    public string SensorColumnHeader => LanguageResources.ColumnSensor;

    /// <summary>
    /// Gets the localized current value column header.
    /// </summary>
    public string ValueColumnHeader => LanguageResources.ColumnValue;

    /// <summary>
    /// Gets the localized minimum value column header.
    /// </summary>
    public string MinColumnHeader => LanguageResources.ColumnMinimum;

    /// <summary>
    /// Gets the localized maximum value column header.
    /// </summary>
    public string MaxColumnHeader => LanguageResources.ColumnMaximum;

    /// <summary>
    /// Gets whether the current value column is visible.
    /// </summary>
    public bool ShowValueColumn
    {
        get { return _showValueColumn; }
        private set { SetProperty(ref _showValueColumn, value); }
    }

    /// <summary>
    /// Gets whether the minimum value column is visible.
    /// </summary>
    public bool ShowMinColumn
    {
        get { return _showMinColumn; }
        private set { SetProperty(ref _showMinColumn, value); }
    }

    /// <summary>
    /// Gets whether the maximum value column is visible.
    /// </summary>
    public bool ShowMaxColumn
    {
        get { return _showMaxColumn; }
        private set { SetProperty(ref _showMaxColumn, value); }
    }

    /// <summary>
    /// Sets column visibility, the theme and the temperature unit. Reconciles the cached snapshot if the unit changes.
    /// </summary>
    /// <param name="settings">The column visibility and temperature preferences.</param>
    public void ApplySettings(AppSettings settings)
    {
        ShowValueColumn = settings.ShowValueColumn;
        ShowMinColumn = settings.ShowMinColumn;
        ShowMaxColumn = settings.ShowMaxColumn;

        Dashboard.TemperatureUnit = settings.TemperatureUnit;

        Themes.Show(settings.Theme);
        UseColors(settings.Theme);

        if (_readings.TemperatureUnit != settings.TemperatureUnit)
        {
            _readings.TemperatureUnit = settings.TemperatureUnit;

            foreach (CardSurfaceViewModel surface in new CardSurfaceViewModel[] { Overlay, Widgets, Taskbar })
                surface.Heat.Refresh();
        }

        UpdateCards();

        if (_tree.TemperatureUnit != settings.TemperatureUnit)
        {
            _tree.TemperatureUnit = settings.TemperatureUnit;

            if (_latestSnapshot != null)
                _tree.Reconcile(Hardware, _latestSnapshot.Roots);
        }
    }

    /// <summary>
    /// Gets the latest localized monitoring status.
    /// </summary>
    public string Status
    {
        get { return _status; }
        private set { SetProperty(ref _status, value); }
    }

    /// <summary>
    /// Stores the sensor snapshot and clears the previous monitoring error.
    /// Reconciles the tree. Updates the monitoring status.
    /// </summary>
    /// <param name="snapshot">The latest sensor tree snapshot.</param>
    public void Apply(SensorTreeSnapshot snapshot)
    {
        _latestSnapshot = snapshot;
        _monitoringError = null;

        // The graphs need every reading. The tree has hundreds of rows and only updates while it is open.
        Dashboard.Apply(snapshot);

        _readings.Add(Dashboard.Readings);
        UpdateCards();

        if (IsWindowShown && IsSensorsPage)
            _tree.Reconcile(Hardware, snapshot.Roots);

        UpdateSensorAccess();
        UpdateStatus();
    }

    /// <summary>
    /// Shows a new reading of the running apps.
    /// </summary>
    /// <param name="snapshot">The reading.</param>
    public void Apply(AppUsageSnapshot snapshot)
    {
        _latestUsage = snapshot;
        Dashboard.SetProcessorClock(snapshot.ProcessorClock);
        _readings.Add(snapshot);
        UpdateCards();

        if (!IsWindowShown)
            return;

        if (IsDashboardPage)
            DashboardApps.Apply(snapshot);
        else if (IsAppsPage)
            AllApps.Apply(snapshot);
    }

    /// <summary>
    /// Shows a new reading of the running game.
    /// </summary>
    /// <param name="snapshot">The reading.</param>
    public void Apply(GameSnapshot snapshot) => Overlay.Apply(snapshot);

    /// <summary>
    /// Gives readings and apps the colours of a theme.
    /// </summary>
    private void UseColors(AppTheme theme)
    {
        ThemePalette palette = ThemePalette.Get(theme);

        if (ThemePalette.Current == palette)
            return;

        ThemePalette.Current = palette;

        Overlay.RefreshColors();
        Widgets.RefreshColors();
        Taskbar.RefreshColors();
        DashboardApps.Refresh();
        AllApps.Refresh();
    }

    // The first readings after the start can be incomplete.
    private bool IsProcessorTemperatureMissing => OperatingSystem.IsWindows() && _missingTemperatures >= 3;

    /// <summary>
    /// Notices whether the processor temperature stays missing.
    /// </summary>
    private void UpdateSensorAccess()
    {
        bool wasMissing = IsProcessorTemperatureMissing;

        _missingTemperatures = Dashboard.Readings.Processor is { Temperature: null } ? Math.Min(_missingTemperatures + 1, 3) : 0;

        if (IsProcessorTemperatureMissing == wasMissing)
            return;

        OnPropertyChanged(nameof(NeedsAdministrator));
        OnPropertyChanged(nameof(IsSensorDriverMissing));
    }

    /// <summary>
    /// Shows the current readings in the overlay, the widgets and the taskbar display.
    /// </summary>
    private void UpdateCards()
    {
        Overlay.Update();
        Widgets.Update();
        Taskbar.Update();
    }

    /// <summary>
    /// Shows the latest readings on the page that was just opened.
    /// </summary>
    private void UpdatePage()
    {
        Overlay.IsPageOpen = IsWindowShown && IsOverlayPage;
        Widgets.IsPageOpen = IsWindowShown && IsWidgetsPage;
        Taskbar.IsPageOpen = IsWindowShown && IsTaskbarPage;

        if (IsWindowShown && IsSensorsPage && _latestSnapshot != null)
            _tree.Reconcile(Hardware, _latestSnapshot.Roots);

        if (_latestUsage != null)
            Apply(_latestUsage);
    }

    /// <summary>
    /// Raises change notifications for the column headers.
    /// Reconciles the latest snapshot when available. Updates the localized status.
    /// </summary>
    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(SensorColumnHeader));
        OnPropertyChanged(nameof(ValueColumnHeader));
        OnPropertyChanged(nameof(MinColumnHeader));
        OnPropertyChanged(nameof(MaxColumnHeader));

        Dashboard.Refresh();
        DashboardApps.Refresh();
        AllApps.Refresh();
        Overlay.Refresh();
        Widgets.Refresh();
        Taskbar.Refresh();
        Themes.Refresh();

        if (_latestSnapshot != null)
            _tree.Reconcile(Hardware, _latestSnapshot.Roots);

        UpdateStatus();
    }

    /// <summary>
    /// Formats the monitoring status from the current error or snapshot.
    /// </summary>
    private void UpdateStatus()
    {
        OnPropertyChanged(nameof(HasError));

        if (_monitoringError != null)
        {
            Status = string.Format(CultureInfo.CurrentCulture, LanguageResources.StatusMonitoringUnavailableFormat, _monitoringError);
            return;
        }

        if (_latestSnapshot == null)
        {
            Status = LanguageResources.StatusSearching;
            return;
        }

        string format = _latestSnapshot.Roots.Count > 0 && _latestSnapshot.Roots[0].Children.Count == 0
            ? LanguageResources.StatusUpdatedNoHardwareFormat
            : LanguageResources.StatusUpdatedFormat;

        CultureInfo systemCulture = AppCulture.SystemFormattingCulture;

        Status = string.Format(systemCulture, format, _latestSnapshot.Updated.ToString("T", systemCulture));
    }

    /// <summary>
    /// Records a monitoring error and updates the localized status.
    /// </summary>
    /// <param name="message">The monitoring error detail. A null value clears the recorded error.</param>
    public void ShowError(string message)
    {
        _monitoringError = message;

        UpdateStatus();
    }

    /// <summary>
    /// Checks whether a settings dialog service is available.
    /// </summary>
    /// <returns>True when the dialog service is set.</returns>
    private bool CanOpenSettings() => _settingsDialogService != null;

    /// <summary>
    /// Opens the settings dialog through the configured service.
    /// </summary>
    /// <returns>The dialog service's task.</returns>
    private Task OpenSettingsAsync() => _settingsDialogService.ShowAsync();
}
