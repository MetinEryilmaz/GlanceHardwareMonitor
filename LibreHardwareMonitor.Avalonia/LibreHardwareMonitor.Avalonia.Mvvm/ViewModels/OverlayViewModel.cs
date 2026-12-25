// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// The pictures behind the preview.
/// </summary>
public enum OverlayScene
{
    /// <summary>A game with example frames per second.</summary>
    Game,

    /// <summary>The desktop without a game.</summary>
    Desktop
}

/// <summary>
/// The overlay together with its settings page.
/// </summary>
public sealed class OverlayViewModel : CardSurfaceViewModel
{
    private readonly IReadOnlyList<ChoiceViewModel> _overlayChoices;
    private IReadOnlyList<ChoiceViewModel> _displayChoices = [];
    private IReadOnlyList<OverlayDisplay> _displays = [];

    private OverlayScene _scene;
    private bool _isOpen;
    private bool _wasOpenedByGame;
    private bool _isShortcutTaken;
    private GameSnapshot _game = GameSnapshot.None;

    /// <summary>
    /// Creates the overlay for the XAML previewer.
    /// </summary>
    /// <param name="settings">The preferences.</param>
    public OverlayViewModel(OverlaySettings settings)
        : this(settings, new PartReadings())
    {
    }

    /// <summary>
    /// Creates the overlay. It starts hidden.
    /// </summary>
    /// <param name="settings">The preferences.</param>
    /// <param name="readings">The readings to show.</param>
    internal OverlayViewModel(OverlaySettings settings, PartReadings readings)
        : base("overlay", settings, readings)
    {
        Scenes = ChoiceViewModel.Create("overlayScene", () => _scene, SetScene, scene => scene == OverlayScene.Game ? LanguageResources.OverlayPreviewGame : LanguageResources.OverlayPreviewDesktop);

        Shortcuts = ChoiceViewModel.Create("overlayShortcut", () => Settings.Shortcut, value => Change(Settings with { Shortcut = value }), value => value switch
        {
            OverlayShortcut.CtrlShiftO => LanguageResources.OverlayShortcutCtrlShift,
            OverlayShortcut.CtrlAltO => LanguageResources.OverlayShortcutCtrlAlt,
            _ => LanguageResources.OverlayShortcutOff
        });

        HorizontalPlaces =
        [
            CreatePlace("overlayHorizontal", () => LanguageResources.OverlayLeft, 0, () => Settings.HorizontalPosition, value => HorizontalPosition = value),
            CreatePlace("overlayHorizontal", () => LanguageResources.OverlayCenter, 50, () => Settings.HorizontalPosition, value => HorizontalPosition = value),
            CreatePlace("overlayHorizontal", () => LanguageResources.OverlayRight, 100, () => Settings.HorizontalPosition, value => HorizontalPosition = value)
        ];

        VerticalPlaces =
        [
            CreatePlace("overlayVertical", () => LanguageResources.OverlayTop, 0, () => Settings.VerticalPosition, value => VerticalPosition = value),
            CreatePlace("overlayVertical", () => LanguageResources.OverlayMiddle, 50, () => Settings.VerticalPosition, value => VerticalPosition = value),
            CreatePlace("overlayVertical", () => LanguageResources.OverlayBottom, 100, () => Settings.VerticalPosition, value => VerticalPosition = value)
        ];

        _overlayChoices = [.. Scenes, .. Shortcuts, .. HorizontalPlaces, .. VerticalPlaces];
    }

    /// <summary>Gets the preferences.</summary>
    public new OverlaySettings Settings => (OverlaySettings)base.Settings;

    /// <summary>Gets the pictures behind the preview.</summary>
    public IReadOnlyList<ChoiceViewModel> Scenes { get; }

    /// <summary>Gets the shortcuts.</summary>
    public IReadOnlyList<ChoiceViewModel> Shortcuts { get; }

    /// <summary>Gets the displays that the overlay can use.</summary>
    public IReadOnlyList<ChoiceViewModel> DisplayChoices
    {
        get { return _displayChoices; }
        private set { SetProperty(ref _displayChoices, value); }
    }

    /// <summary>Gets the quick choices between the left and the right edge.</summary>
    public IReadOnlyList<ChoiceViewModel> HorizontalPlaces { get; }

    /// <summary>Gets the quick choices between the upper and the lower edge.</summary>
    public IReadOnlyList<ChoiceViewModel> VerticalPlaces { get; }

    /// <summary>Gets the connected display that the user chose. A null value indicates that the application chooses.</summary>
    public OverlayDisplay Display => Settings.Display?.FindIn(_displays);

    /// <summary>Gets or sets the place between the left and the right edge in percent.</summary>
    public double HorizontalPosition
    {
        get { return Settings.HorizontalPosition; }
        set
        {
            if ((int)value != Settings.HorizontalPosition)
                Change((Settings with { HorizontalPosition = (int)value }).Normalize());
        }
    }

    /// <summary>Gets or sets the place between the upper and the lower edge in percent.</summary>
    public double VerticalPosition
    {
        get { return Settings.VerticalPosition; }
        set
        {
            if ((int)value != Settings.VerticalPosition)
                Change((Settings with { VerticalPosition = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written place between the left and the right edge.</summary>
    public string HorizontalPositionText => string.Format(CultureInfo.CurrentCulture, LanguageResources.PercentFormat, Settings.HorizontalPosition);

    /// <summary>Gets the written place between the upper and the lower edge.</summary>
    public string VerticalPositionText => string.Format(CultureInfo.CurrentCulture, LanguageResources.PercentFormat, Settings.VerticalPosition);

    /// <inheritdoc/>
    public override bool IsOpen => _isOpen;

    /// <inheritdoc/>
    public override string OrderNote => LanguageResources.ItemsOrderOverlay;

    /// <inheritdoc/>
    public override string ToggleText => IsOpen ? LanguageResources.OverlayHide : LanguageResources.OverlayShow;

    /// <summary>Gets whether the preview shows a game.</summary>
    public bool IsGameScene => _scene == OverlayScene.Game;

    /// <summary>Gets whether the preview needs example frames per second, because no game is running.</summary>
    private bool IsExample => IsGameScene && !Game.IsRunning;

    /// <summary>Gets what the numbers in the preview are.</summary>
    public string PreviewNote => IsExample ? LanguageResources.OverlayPreviewExample : LanguageResources.OverlayPreviewLive;

    /// <summary>Gets whether games and shortcuts can be noticed on this operating system.</summary>
    public bool IsAutomaticSupported => OperatingSystem.IsWindows();

    /// <summary>Gets the running game.</summary>
    public GameSnapshot Game
    {
        get { return _game; }
        private set
        {
            if (SetProperty(ref _game, value))
                OnPropertyChanged(nameof(PreviewNote));
        }
    }

    /// <summary>Gets or sets whether another program already uses the shortcut.</summary>
    public bool IsShortcutTaken
    {
        get { return _isShortcutTaken; }
        set { SetProperty(ref _isShortcutTaken, value); }
    }

    /// <summary>Gets or sets whether the overlay opens and closes together with games.</summary>
    public bool OpenWithGame
    {
        get { return Settings.OpenWithGame; }
        set
        {
            if (value != OpenWithGame)
                Change(Settings with { OpenWithGame = value });
        }
    }

    /// <summary>Gets whether the frames per second are on the screen.</summary>
    public bool NeedsFrames => IsOpen && Settings.ShowFrames;

    /// <inheritdoc/>
    private protected override PartReadings PreviewReadings => IsExample ? Readings.WithExampleGame() : Readings;

    /// <summary>
    /// Offers the connected displays.
    /// </summary>
    /// <param name="displays">The displays from left to right.</param>
    public void SetDisplays(IReadOnlyList<OverlayDisplay> displays)
    {
        if (_displays.SequenceEqual(displays))
            return;

        _displays = displays;

        DisplayChoices = ChoiceViewModel.CreateDisplays("overlayDisplay", displays, () => LanguageResources.OverlayDisplayAutomatic, () => Display, display => Change(Settings with { Display = display }));
        OnPropertyChanged(nameof(Display));
    }

    /// <inheritdoc/>
    public override void Toggle()
    {
        // From now on the user decides, even if a game opened it.
        _wasOpenedByGame = false;
        SetOpen(!IsOpen);
    }

    /// <summary>
    /// Shows a new reading of the running game. Opens the overlay for a new game and closes it afterwards.
    /// </summary>
    internal void Apply(GameSnapshot game)
    {
        bool isNew = game.IsRunning && game.ProcessId != Game.ProcessId;

        Readings.Add(game);
        Game = game;

        if (isNew && Settings.OpenWithGame && !IsOpen)
        {
            _wasOpenedByGame = true;
            SetOpen(true);
        }
        else if (!game.IsRunning && _wasOpenedByGame)
        {
            _wasOpenedByGame = false;
            SetOpen(false);
        }

        Update();
    }

    /// <inheritdoc/>
    protected override CardSettings CreateDefaults() => new OverlaySettings();

    /// <inheritdoc/>
    protected override void RefreshSettings()
    {
        base.RefreshSettings();
        OnPropertyChanged(nameof(OpenWithGame));
        OnPropertyChanged(nameof(HorizontalPosition));
        OnPropertyChanged(nameof(HorizontalPositionText));
        OnPropertyChanged(nameof(VerticalPosition));
        OnPropertyChanged(nameof(VerticalPositionText));
        OnPropertyChanged(nameof(PreviewNote));
    }

    /// <inheritdoc/>
    protected override void RefreshChoices()
    {
        base.RefreshChoices();

        foreach (ChoiceViewModel choice in _overlayChoices.Concat(DisplayChoices))
            choice.Refresh();
    }

    private static ChoiceViewModel CreatePlace(string group, Func<string> getLabel, int place, Func<int> get, Action<int> set) => new(group, getLabel, () => get() == place, () => set(place));

    private void SetOpen(bool isOpen)
    {
        if (_isOpen == isOpen)
            return;

        _isOpen = isOpen;

        // The cards rest while they are hidden, so they first catch up.
        if (isOpen)
            Cards.Update(Readings);

        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(ToggleText));
    }

    private void SetScene(OverlayScene scene)
    {
        _scene = scene;

        RefreshChoices();
        OnPropertyChanged(nameof(IsGameScene));
        OnPropertyChanged(nameof(PreviewNote));
        UpdatePreview();
    }
}
