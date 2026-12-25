// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// The small display on the taskbar together with its settings page.
/// </summary>
public sealed class TaskbarViewModel : CardSurfaceViewModel
{
    private IReadOnlyList<ChoiceViewModel> _displayChoices = [];
    private IReadOnlyList<OverlayDisplay> _displays = [];
    private bool _isBlockedByIcons;

    /// <summary>
    /// Creates the taskbar display for the XAML previewer.
    /// </summary>
    /// <param name="settings">The preferences.</param>
    public TaskbarViewModel(TaskbarSettings settings)
        : this(settings, new PartReadings())
    {
    }

    /// <summary>
    /// Creates the taskbar display.
    /// </summary>
    /// <param name="settings">The preferences.</param>
    /// <param name="readings">The readings to show.</param>
    internal TaskbarViewModel(TaskbarSettings settings, PartReadings readings)
        : base("taskbar", settings, readings)
    {
    }

    /// <summary>Gets the preferences.</summary>
    public new TaskbarSettings Settings => (TaskbarSettings)base.Settings;

    /// <summary>Gets whether this operating system has a suitable taskbar.</summary>
    public bool IsSupported => OperatingSystem.IsWindows();

    /// <inheritdoc/>
    public override bool IsOpen => Settings.IsOpen && IsSupported;

    /// <inheritdoc/>
    public override string OrderNote => LanguageResources.ItemsOrderTaskbar;

    /// <inheritdoc/>
    public override string ToggleText => IsOpen ? LanguageResources.TaskbarHide : LanguageResources.TaskbarShow;

    /// <summary>Gets the displays whose taskbar can be used.</summary>
    public IReadOnlyList<ChoiceViewModel> DisplayChoices
    {
        get { return _displayChoices; }
        private set { SetProperty(ref _displayChoices, value); }
    }

    /// <summary>Gets the connected display that the user chose. A null value selects the main display.</summary>
    public OverlayDisplay Display => Settings.Display?.FindIn(_displays);

    /// <summary>Gets the largest distance from the left edge.</summary>
    public double MaximumOffset => TaskbarSettings.MaximumOffset;

    /// <summary>Gets or sets the distance from the left edge in pixels.</summary>
    public double Offset
    {
        get { return Settings.Offset; }
        set
        {
            if ((int)value != Settings.Offset)
                Change((Settings with { Offset = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written distance from the left edge.</summary>
    public string OffsetText => $"{Settings.Offset} px";

    /// <summary>Gets the smallest distance between two columns.</summary>
    public double MinimumSpacing => TaskbarSettings.MinimumSpacing;

    /// <summary>Gets the largest distance between two columns.</summary>
    public double MaximumSpacing => TaskbarSettings.MaximumSpacing;

    /// <summary>Gets or sets the distance between two columns in pixels.</summary>
    public double Spacing
    {
        get { return Settings.Spacing; }
        set
        {
            if ((int)value != Settings.Spacing)
                Change((Settings with { Spacing = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written distance between two columns.</summary>
    public string SpacingText => $"{Settings.Spacing} px";

    /// <summary>Gets or sets whether the icons of the taskbar start at the left edge, where the display would cover them.</summary>
    public bool IsBlockedByIcons
    {
        get { return _isBlockedByIcons; }
        set { SetProperty(ref _isBlockedByIcons, value); }
    }

    /// <summary>
    /// Offers the connected displays.
    /// </summary>
    /// <param name="displays">The displays from left to right.</param>
    public void SetDisplays(IReadOnlyList<OverlayDisplay> displays)
    {
        if (_displays.SequenceEqual(displays))
            return;

        _displays = displays;
        DisplayChoices = ChoiceViewModel.CreateDisplays("taskbarDisplay", displays, () => LanguageResources.TaskbarMainDisplay, () => Display, display => Change(Settings with { Display = display }));
        OnPropertyChanged(nameof(Display));
    }

    /// <inheritdoc/>
    public override void Toggle() => Change(Settings with { IsOpen = !IsOpen });

    /// <inheritdoc/>
    protected override CardSettings CreateDefaults() => new TaskbarSettings { IsOpen = Settings.IsOpen };

    /// <inheritdoc/>
    protected override void RefreshSettings()
    {
        base.RefreshSettings();
        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(ToggleText));
        OnPropertyChanged(nameof(Offset));
        OnPropertyChanged(nameof(OffsetText));
        OnPropertyChanged(nameof(Spacing));
        OnPropertyChanged(nameof(SpacingText));
    }

    /// <inheritdoc/>
    protected override void RefreshChoices()
    {
        base.RefreshChoices();

        foreach (ChoiceViewModel choice in DisplayChoices)
            choice.Refresh();
    }
}
