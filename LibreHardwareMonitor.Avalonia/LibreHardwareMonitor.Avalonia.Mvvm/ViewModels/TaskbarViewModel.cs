// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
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
        RowChoices = ChoiceViewModel.Create("taskbarRows", () => Settings.Rows, value => Change(Settings with { Rows = value }), value => value switch
        {
            TaskbarRows.One => LanguageResources.TaskbarRowsOne,
            _ => LanguageResources.TaskbarRowsTwo
        });

        GraphChoices = ChoiceViewModel.Create("taskbarGraph", () => Settings.Graph, value => Change(Settings with { Graph = value }), value => value switch
        {
            TaskbarGraph.Bar => LanguageResources.TaskbarGraphBar,
            _ => LanguageResources.TaskbarGraphHistory
        });

        BackgroundChoices = ChoiceViewModel.Create("taskbarBackground", () => Settings.Background, value => Change(Settings with { Background = value }), value => value switch
        {
            TaskbarBackground.Automatic => LanguageResources.TaskbarBackgroundAutomatic,
            TaskbarBackground.None => LanguageResources.TaskbarBackgroundNone,
            _ => LanguageResources.TaskbarBackgroundSolid
        });
    }

    /// <summary>Gets the preferences.</summary>
    public new TaskbarSettings Settings => (TaskbarSettings)base.Settings;

    /// <summary>Gets whether this operating system has a suitable taskbar.</summary>
    public bool IsSupported => OperatingSystem.IsWindows();

    /// <inheritdoc/>
    public override bool IsOpen => Settings.IsOpen && IsSupported;

    /// <inheritdoc/>
    public override string OrderNote => Settings.Rows == TaskbarRows.One ? LanguageResources.ItemsOrderTaskbarOne : LanguageResources.ItemsOrderTaskbar;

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

    /// <summary>Gets the numbers of rows.</summary>
    public IReadOnlyList<ChoiceViewModel> RowChoices { get; }

    /// <summary>Gets what the small graphs can show.</summary>
    public IReadOnlyList<ChoiceViewModel> GraphChoices { get; }

    /// <summary>Gets the choices for the background.</summary>
    public IReadOnlyList<ChoiceViewModel> BackgroundChoices { get; }

    /// <summary>Gets whether the display always has a background.</summary>
    public bool HasSolidBackground => Settings.Background == TaskbarBackground.Solid;

    /// <summary>Gets or sets whether thin vertical lines separate the columns.</summary>
    public bool HasSeparators
    {
        get { return Settings.HasSeparators; }
        set
        {
            if (value != Settings.HasSeparators)
                Change(Settings with { HasSeparators = value });
        }
    }

    /// <summary>Gets or sets whether a thin horizontal line separates the rows.</summary>
    public bool HasRowSeparator
    {
        get { return Settings.HasRowSeparator; }
        set
        {
            if (value != Settings.HasRowSeparator)
                Change(Settings with { HasRowSeparator = value });
        }
    }

    /// <summary>Gets whether the display has two rows.</summary>
    public bool HasTwoRows => Settings.Rows == TaskbarRows.Two;

    /// <summary>Gets the largest distance from the middle of the taskbar.</summary>
    public double MaximumVerticalOffset => TaskbarSettings.MaximumVerticalOffset;

    /// <summary>Gets the largest distance below the middle of the taskbar.</summary>
    public double MinimumVerticalOffset => -TaskbarSettings.MaximumVerticalOffset;

    /// <summary>Gets or sets how far the numbers are above the middle of the taskbar.</summary>
    public double VerticalOffset
    {
        get { return Settings.VerticalOffset; }
        set
        {
            if ((int)value != Settings.VerticalOffset)
                Change((Settings with { VerticalOffset = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written value of <see cref="VerticalOffset"/>.</summary>
    public string VerticalOffsetText => Settings.VerticalOffset switch
    {
        0 => LanguageResources.TaskbarCentered,
        > 0 => string.Format(CultureInfo.CurrentCulture, LanguageResources.TaskbarUpFormat, Settings.VerticalOffset),
        _ => string.Format(CultureInfo.CurrentCulture, LanguageResources.TaskbarDownFormat, -Settings.VerticalOffset)
    };

    /// <summary>Gets the largest space on the left and on the right.</summary>
    public double MaximumBackgroundWidth => TaskbarSettings.MaximumBackgroundWidth;

    /// <summary>Gets the largest space above and below.</summary>
    public double MaximumBackgroundHeight => TaskbarSettings.MaximumBackgroundHeight;

    /// <summary>Gets or sets the space on the left of the numbers.</summary>
    public double BackgroundLeft
    {
        get { return Settings.BackgroundLeft; }
        set
        {
            if ((int)value != Settings.BackgroundLeft)
                Change((Settings with { BackgroundLeft = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written value of <see cref="BackgroundLeft"/>.</summary>
    public string BackgroundLeftText => $"{Settings.BackgroundLeft} px";

    /// <summary>Gets or sets the space on the right of the numbers.</summary>
    public double BackgroundRight
    {
        get { return Settings.BackgroundRight; }
        set
        {
            if ((int)value != Settings.BackgroundRight)
                Change((Settings with { BackgroundRight = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written value of <see cref="BackgroundRight"/>.</summary>
    public string BackgroundRightText => $"{Settings.BackgroundRight} px";

    /// <summary>Gets or sets the space above the numbers.</summary>
    public double BackgroundTop
    {
        get { return Settings.BackgroundTop; }
        set
        {
            if ((int)value != Settings.BackgroundTop)
                Change((Settings with { BackgroundTop = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written value of <see cref="BackgroundTop"/>.</summary>
    public string BackgroundTopText => $"{Settings.BackgroundTop} px";

    /// <summary>Gets or sets the space below the numbers.</summary>
    public double BackgroundBottom
    {
        get { return Settings.BackgroundBottom; }
        set
        {
            if ((int)value != Settings.BackgroundBottom)
                Change((Settings with { BackgroundBottom = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written value of <see cref="BackgroundBottom"/>.</summary>
    public string BackgroundBottomText => $"{Settings.BackgroundBottom} px";

    /// <summary>Gets the largest radius of the corners.</summary>
    public double MaximumCornerRadius => TaskbarSettings.MaximumCornerRadius;

    /// <summary>Gets or sets the radius of the corners in pixels.</summary>
    public double CornerRadius
    {
        get { return Settings.CornerRadius; }
        set
        {
            if ((int)value != Settings.CornerRadius)
                Change((Settings with { CornerRadius = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written radius of the corners.</summary>
    public string CornerRadiusText => $"{Settings.CornerRadius} px";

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
        OnPropertyChanged(nameof(OrderNote));
        OnPropertyChanged(nameof(HasSolidBackground));
        OnPropertyChanged(nameof(HasSeparators));
        OnPropertyChanged(nameof(HasRowSeparator));
        OnPropertyChanged(nameof(HasTwoRows));
        OnPropertyChanged(nameof(VerticalOffset));
        OnPropertyChanged(nameof(VerticalOffsetText));
        OnPropertyChanged(nameof(BackgroundLeft));
        OnPropertyChanged(nameof(BackgroundLeftText));
        OnPropertyChanged(nameof(BackgroundRight));
        OnPropertyChanged(nameof(BackgroundRightText));
        OnPropertyChanged(nameof(BackgroundTop));
        OnPropertyChanged(nameof(BackgroundTopText));
        OnPropertyChanged(nameof(BackgroundBottom));
        OnPropertyChanged(nameof(BackgroundBottomText));
        OnPropertyChanged(nameof(CornerRadius));
        OnPropertyChanged(nameof(CornerRadiusText));
    }

    /// <inheritdoc/>
    protected override void RefreshChoices()
    {
        base.RefreshChoices();

        foreach (ChoiceViewModel choice in (IEnumerable<ChoiceViewModel>)[.. DisplayChoices, .. RowChoices, .. GraphChoices, .. BackgroundChoices])
            choice.Refresh();
    }
}
