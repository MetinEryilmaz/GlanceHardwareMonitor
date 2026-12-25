// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// A switch that shows or hides one card.
/// </summary>
public sealed class PartSwitchViewModel : ObservableObject
{
    private readonly CardSurfaceViewModel _surface;

    /// <summary>
    /// Creates a switch.
    /// </summary>
    internal PartSwitchViewModel(CardSurfaceViewModel surface, HardwarePart part)
    {
        _surface = surface;
        Part = part;
    }

    /// <summary>Gets the part that the card shows.</summary>
    public HardwarePart Part { get; }

    /// <summary>Gets the name of the part.</summary>
    public string Name => PartReadings.GetName(Part);

    /// <summary>Gets the colour of the part as a hexadecimal value.</summary>
    public string Color => PartCardViewModel.GetColor(Part);

    /// <summary>Gets or sets whether the card is shown.</summary>
    public bool IsShown
    {
        get { return _surface.Settings.IsShown(Part); }
        set
        {
            if (value != IsShown)
                _surface.Change(_surface.Settings.WithPart(Part, value));
        }
    }

    /// <summary>
    /// Shows the colour of a new theme.
    /// </summary>
    internal void RefreshColor() => OnPropertyChanged(nameof(Color));

    /// <summary>
    /// Shows the current name and state.
    /// </summary>
    internal void Refresh()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(IsShown));
    }
}

/// <summary>
/// A place outside the main window that shows cards, together with its settings page.
/// </summary>
public abstract class CardSurfaceViewModel : ObservableObject
{
    private readonly IReadOnlyList<ChoiceViewModel> _choices;
    private bool _isPageOpen;

    /// <summary>
    /// Creates the cards and the options.
    /// </summary>
    /// <param name="group">A name that keeps the options apart from those of other places.</param>
    /// <param name="settings">The preferences.</param>
    /// <param name="readings">The readings to show.</param>
    private protected CardSurfaceViewModel(string group, CardSettings settings, PartReadings readings)
    {
        Settings = settings;
        Readings = readings;
        Cards = new PartCardsViewModel(settings);
        Preview = new PartCardsViewModel(settings);

        ToggleCommand = new RelayCommand(Toggle);
        ResetCommand = new RelayCommand(() => Change(CreateDefaults()));

        Details = ChoiceViewModel.Create(group + "Detail", () => Settings.Detail, value => Change(Settings with { Detail = value }), value => value switch
        {
            CardDetail.Compact => LanguageResources.OverlayDetailCompact,
            CardDetail.Standard => LanguageResources.OverlayDetailStandard,
            _ => LanguageResources.OverlayDetailDetailed
        });

        Labels = ChoiceViewModel.Create(group + "Labels", () => Settings.Labels, value => Change(Settings with { Labels = value }), value => value switch
        {
            PartLabelStyle.Names => LanguageResources.OverlayLabelNames,
            PartLabelStyle.Icons => LanguageResources.OverlayLabelIcons,
            _ => LanguageResources.OverlayLabelDevices
        });

        MemoryFormats = ChoiceViewModel.Create(group + "Memory",
            () => Settings.MemoryFormat,
            value => Change(Settings with { MemoryFormat = value }),
            value => Readings.GetAmount(HardwarePart.Memory, value));

        VideoMemoryFormats = ChoiceViewModel.Create(group + "VideoMemory",
            () => Settings.VideoMemoryFormat,
            value => Change(Settings with { VideoMemoryFormat = value }),
            value => Readings.GetAmount(HardwarePart.VideoMemory, value));

        _choices = [.. Details, .. Labels, .. MemoryFormats, .. VideoMemoryFormats];
        Items = new ObservableCollection<CardItemViewModel>(settings.Items.Select(item => new CardItemViewModel(this, new PartSwitchViewModel(this, item.Part))));

        foreach (CardItemViewModel item in Items)
            item.Refresh();
    }

    /// <summary>
    /// Occurs when the user changed a preference.
    /// </summary>
    public event Action SettingsChanged;

    /// <summary>Gets the preferences.</summary>
    public CardSettings Settings { get; private set; }

    /// <summary>Gets the cards on the screen.</summary>
    public PartCardsViewModel Cards { get; }

    /// <summary>Gets the cards in the preview.</summary>
    public PartCardsViewModel Preview { get; }

    /// <summary>Gets the detail levels.</summary>
    public IReadOnlyList<ChoiceViewModel> Details { get; }

    /// <summary>Gets the label styles.</summary>
    public IReadOnlyList<ChoiceViewModel> Labels { get; }

    /// <summary>Gets the formats for the RAM.</summary>
    public IReadOnlyList<ChoiceViewModel> MemoryFormats { get; }

    /// <summary>Gets the formats for the memory of the graphics card.</summary>
    public IReadOnlyList<ChoiceViewModel> VideoMemoryFormats { get; }

    /// <summary>Gets the options of the parts in their order.</summary>
    public ObservableCollection<CardItemViewModel> Items { get; }

    /// <summary>Gets the explanation of the order.</summary>
    public abstract string OrderNote { get; }

    /// <summary>Gets the command that shows or hides the cards.</summary>
    public IRelayCommand ToggleCommand { get; }

    /// <summary>Gets the command that restores the original preferences.</summary>
    public IRelayCommand ResetCommand { get; }

    /// <summary>Gets whether the cards are on the screen.</summary>
    public abstract bool IsOpen { get; }

    /// <summary>Gets the text of the button that shows or hides the cards.</summary>
    public abstract string ToggleText { get; }

    /// <summary>Gets or sets the size in percent.</summary>
    public double Size
    {
        get { return Settings.Size; }
        set
        {
            if ((int)value != Settings.Size)
                Change((Settings with { Size = (int)value }).Normalize());
        }
    }

    /// <summary>Gets or sets the transparency in percent.</summary>
    public double Transparency
    {
        get { return Settings.Transparency; }
        set
        {
            if ((int)value != Settings.Transparency)
                Change((Settings with { Transparency = (int)value }).Normalize());
        }
    }

    /// <summary>Gets the written size.</summary>
    public string SizeText => string.Format(CultureInfo.CurrentCulture, LanguageResources.PercentFormat, Settings.Size);

    /// <summary>Gets the written transparency.</summary>
    public string TransparencyText => string.Format(CultureInfo.CurrentCulture, LanguageResources.PercentFormat, Settings.Transparency);

    /// <summary>Gets whether a visible card lists the running apps.</summary>
    public bool NeedsAppUsage => (IsOpen || IsPageOpen) && Settings.IsShown(HardwarePart.Memory) && Settings.GetInfo(HardwarePart.Memory).HasFlag(CardInfo.Apps);

    /// <summary>Gets or sets whether the settings page is open.</summary>
    internal bool IsPageOpen
    {
        get { return _isPageOpen; }
        set
        {
            _isPageOpen = value;

            if (!value)
                return;

            RefreshChoices();
            UpdatePreview();
        }
    }

    /// <summary>Gets the readings to show.</summary>
    private protected PartReadings Readings { get; }

    /// <summary>Gets the readings for the preview.</summary>
    private protected virtual PartReadings PreviewReadings => Readings;

    /// <summary>
    /// Shows or hides the cards.
    /// </summary>
    public abstract void Toggle();

    /// <summary>
    /// Shows the current readings on the visible cards. Hidden cards rest.
    /// </summary>
    internal void Update()
    {
        if (IsOpen)
            Cards.Update(Readings);

        if (IsPageOpen)
            UpdatePreview();
    }

    /// <summary>
    /// Writes all texts again after the language changed.
    /// </summary>
    internal void Refresh()
    {
        RefreshSettings();
        RefreshChoices();
        OnPropertyChanged(nameof(ToggleText));
        OnPropertyChanged(nameof(OrderNote));
        Update();
    }

    /// <summary>
    /// Shows the colours of a new theme.
    /// </summary>
    internal void RefreshColors()
    {
        Cards.RefreshColors();
        Preview.RefreshColors();

        foreach (CardItemViewModel item in Items)
            item.Switch.RefreshColor();

        Update();
    }

    /// <summary>
    /// Uses and saves new preferences.
    /// </summary>
    internal void Change(CardSettings settings)
    {
        Settings = settings;

        Cards.Apply(settings);
        Preview.Apply(settings);
        Update();

        RefreshSettings();
        RefreshChoices();
        SettingsChanged?.Invoke();
    }

    /// <summary>
    /// Creates the original preferences.
    /// </summary>
    protected abstract CardSettings CreateDefaults();

    /// <summary>
    /// Shows the current preferences on the settings page.
    /// </summary>
    protected virtual void RefreshSettings()
    {
        OnPropertyChanged(nameof(Settings));
        OnPropertyChanged(nameof(Size));
        OnPropertyChanged(nameof(SizeText));
        OnPropertyChanged(nameof(Transparency));
        OnPropertyChanged(nameof(TransparencyText));
    }

    /// <summary>
    /// Shows the current options on the settings page.
    /// </summary>
    protected virtual void RefreshChoices()
    {
        foreach (ChoiceViewModel choice in _choices)
            choice.Refresh();

        for (int i = 0; i < Settings.Items.Count; i++)
        {
            int current = Items.IndexOf(Items.First(item => item.Switch.Part == Settings.Items[i].Part));

            // Moving an entry instead of building the list again keeps the keyboard on its button.
            if (current != i)
                Items.Move(current, i);
        }

        foreach (CardItemViewModel item in Items)
        {
            item.Switch.Refresh();
            item.Refresh();
        }
    }

    /// <summary>
    /// Shows the current readings in the preview.
    /// </summary>
    protected void UpdatePreview()
    {
        Preview.Update(PreviewReadings);

        foreach (CardInfoViewModel info in Items.SelectMany(item => item.Infos))
            info.RefreshReadable();
    }

    /// <summary>
    /// Checks whether this PC provides a reading.
    /// </summary>
    internal bool CanRead(HardwarePart part, CardInfo info) => Readings.CanRead(part, info);

    /// <summary>
    /// Gets the name of something that a card can show.
    /// </summary>
    internal string GetInfoName(HardwarePart part, CardInfo info) => PartReadings.GetInfoName(part, info, Settings);
}
