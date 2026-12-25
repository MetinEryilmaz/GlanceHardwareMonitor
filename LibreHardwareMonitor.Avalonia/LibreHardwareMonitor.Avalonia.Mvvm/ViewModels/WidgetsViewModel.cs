// SPDX-License-Identifier: MPL-2.0

using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// The widgets on the desktop together with their settings page.
/// </summary>
public sealed class WidgetsViewModel : CardSurfaceViewModel
{
    /// <summary>
    /// Creates the widgets for the XAML previewer.
    /// </summary>
    /// <param name="settings">The preferences.</param>
    public WidgetsViewModel(WidgetSettings settings)
        : this(settings, new PartReadings())
    {
    }

    /// <summary>
    /// Creates the widgets.
    /// </summary>
    /// <param name="settings">The preferences.</param>
    /// <param name="readings">The readings to show.</param>
    internal WidgetsViewModel(WidgetSettings settings, PartReadings readings)
        : base("widgets", settings, readings)
    {
    }

    /// <summary>Gets the preferences.</summary>
    public new WidgetSettings Settings => (WidgetSettings)base.Settings;

    /// <inheritdoc/>
    public override bool IsOpen => Settings.IsOpen;

    /// <inheritdoc/>
    public override string OrderNote => LanguageResources.ItemsOrderWidgets;

    /// <inheritdoc/>
    public override string ToggleText => IsOpen ? LanguageResources.WidgetsHide : LanguageResources.WidgetsShow;

    /// <summary>Gets or sets whether the widgets stay above other windows.</summary>
    public bool KeepAbove
    {
        get { return Settings.KeepAbove; }
        set
        {
            if (value != KeepAbove)
                Change(Settings with { KeepAbove = value });
        }
    }

    /// <inheritdoc/>
    public override void Toggle() => Change(Settings with { IsOpen = !IsOpen });

    /// <summary>
    /// Remembers where the user put the widgets.
    /// </summary>
    /// <param name="position">The new place.</param>
    public void MoveTo(WidgetPosition position) => Change(Settings with { Position = position });

    /// <inheritdoc/>
    protected override CardSettings CreateDefaults() => new WidgetSettings { IsOpen = IsOpen };

    /// <inheritdoc/>
    protected override void RefreshSettings()
    {
        base.RefreshSettings();
        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(ToggleText));
        OnPropertyChanged(nameof(KeepAbove));
    }
}
