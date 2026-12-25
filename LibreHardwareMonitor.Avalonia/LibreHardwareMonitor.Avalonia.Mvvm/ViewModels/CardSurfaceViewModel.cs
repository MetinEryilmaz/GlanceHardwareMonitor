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
    public string Color => _surface.Settings.Style.GetColor(Part);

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
    /// Shows the current colour.
    /// </summary>
    internal void RefreshColor() => OnPropertyChanged(nameof(Color));

    /// <summary>
    /// Shows the current name and state.
    /// </summary>
    internal void Refresh()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(IsShown));
        RefreshColor();
    }
}

/// <summary>
/// A place outside the main window that shows cards, together with its settings page.
/// </summary>
public abstract class CardSurfaceViewModel : ObservableObject
{
    private readonly IReadOnlyList<ChoiceViewModel> _choices;
    private bool _isPageOpen;
    private bool _isStyleShared;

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
        ShareStyleCommand = new RelayCommand(ShareStyle);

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

        ColorSets = Enum.GetValues<ColorSet>()
            .Select(set => new ChoiceViewModel(group + "Colors", () => GetColorSetName(set), () => Models.ColorSets.IsUsed(Style, set), () => Style = Models.ColorSets.Apply(Style, set)))
            .ToArray();

        NumberColors =
        [
            new ChoiceViewModel(group + "Numbers", () => LanguageResources.StyleNumbersPlain, () => !Style.HasColoredNumbers, () => Style = Style with { HasColoredNumbers = false }),
            new ChoiceViewModel(group + "Numbers", () => LanguageResources.StyleNumbersColored, () => Style.HasColoredNumbers, () => Style = Style with { HasColoredNumbers = true })
        ];

        Thicknesses = ChoiceViewModel.Create(group + "Thickness", () => Style.Thickness, value => Style = Style with { Thickness = value }, value => value switch
        {
            TextThickness.Light => LanguageResources.StyleThicknessLight,
            TextThickness.Original => LanguageResources.StyleThicknessOriginal,
            _ => LanguageResources.StyleThicknessBold
        });

        Edges = ChoiceViewModel.Create(group + "Edge", () => Style.Edge, value => Style = Style with { Edge = value }, value => value switch
        {
            TextEdge.None => LanguageResources.StyleEdgeNone,
            TextEdge.Shadow => LanguageResources.StyleEdgeShadow,
            _ => LanguageResources.StyleEdgeDark
        });

        Smoothings = ChoiceViewModel.Create(group + "Smoothing", () => Style.Smoothing, value => Style = Style with { Smoothing = value }, value => value switch
        {
            TextSmoothing.Automatic => LanguageResources.StyleSmoothingAutomatic,
            TextSmoothing.Smooth => LanguageResources.StyleSmoothingSmooth,
            TextSmoothing.Sharp => LanguageResources.StyleSmoothingSharp,
            _ => LanguageResources.StyleSmoothingPixels
        });

        Colors =
        [
            .. settings.Items.Select(item => item.Part).Order().Select(part => new CardColorViewModel(() => PartReadings.GetName(part),
                () => Style.GetColor(part),
                () => Style.Colors.ContainsKey(part),
                color => Style = Style.WithColor(part, color))),
            new CardColorViewModel(() => LanguageResources.StyleColorText, () => Style.GetTextColor(), () => Style.TextColor != null, color => Style = Style with { TextColor = color }),
            new CardColorViewModel(() => LanguageResources.StyleColorHot, () => Style.GetHotColor(), () => Style.HotColor != null, color => Style = Style with { HotColor = color }),
            new CardColorViewModel(() => LanguageResources.StyleColorBackground, () => Style.GetBackgroundColor(), () => Style.BackgroundColor != null, color => Style = Style with { BackgroundColor = color })
        ];

        Heat = new HeatOptionsViewModel(group, () => Style.Heat, heat => Style = Style with { Heat = heat }, () => Readings.TemperatureUnit);

        _choices = [.. Details, .. Labels, .. MemoryFormats, .. VideoMemoryFormats, .. ColorSets, .. NumberColors, .. Thicknesses, .. Edges, .. Smoothings];
        Items = new ObservableCollection<CardItemViewModel>(settings.Items.Select(item => new CardItemViewModel(this, new PartSwitchViewModel(this, item.Part))));

        foreach (CardItemViewModel item in Items)
            item.Refresh();
    }

    /// <summary>
    /// Occurs when the user changed a preference.
    /// </summary>
    public event Action SettingsChanged;

    /// <summary>
    /// Occurs when the user wants the colours and the text style of this place everywhere.
    /// </summary>
    internal event Action<CardStyle> StyleShared;

    /// <summary>Gets the preferences.</summary>
    public CardSettings Settings { get; private set; }

    /// <summary>Gets the colours and the text style.</summary>
    public CardStyle Style
    {
        get { return Settings.Style; }
        internal set { Change(Settings with { Style = value }); }
    }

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

    /// <summary>Gets the sets of colours.</summary>
    public IReadOnlyList<ChoiceViewModel> ColorSets { get; }

    /// <summary>Gets the single colours.</summary>
    public IReadOnlyList<CardColorViewModel> Colors { get; }

    /// <summary>Gets the options for the colours of temperatures.</summary>
    public HeatOptionsViewModel Heat { get; }

    /// <summary>Gets the choice between plain and coloured readings.</summary>
    public IReadOnlyList<ChoiceViewModel> NumberColors { get; }

    /// <summary>Gets the choices for the thickness of the text.</summary>
    public IReadOnlyList<ChoiceViewModel> Thicknesses { get; }

    /// <summary>Gets the choices for the edge of the text.</summary>
    public IReadOnlyList<ChoiceViewModel> Edges { get; }

    /// <summary>Gets the choices for the smoothing of the text.</summary>
    public IReadOnlyList<ChoiceViewModel> Smoothings { get; }

    /// <summary>Gets or sets the name of the font. An empty name selects the original font.</summary>
    public string FontFamily
    {
        get { return Style.FontFamily; }
        set
        {
            // A list without the saved font reports a missing selection, which is no choice of the user.
            if (value != null && value != Style.FontFamily)
                Style = Style with { FontFamily = value };
        }
    }

    /// <summary>Gets the command that uses the colours and the text style for all places.</summary>
    public IRelayCommand ShareStyleCommand { get; }

    /// <summary>Gets the text of the button that uses the style for all places.</summary>
    public string ShareStyleText => _isStyleShared ? LanguageResources.StyleShared : LanguageResources.StyleShare;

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

        foreach (CardColorViewModel color in Colors)
            color.Refresh();

        Update();
    }

    /// <summary>
    /// Uses and saves new preferences.
    /// </summary>
    internal void Change(CardSettings settings)
    {
        Settings = settings;
        _isStyleShared = false;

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
        OnPropertyChanged(nameof(FontFamily));
        OnPropertyChanged(nameof(ShareStyleText));
    }

    /// <summary>
    /// Shows the current options on the settings page.
    /// </summary>
    protected virtual void RefreshChoices()
    {
        foreach (ChoiceViewModel choice in _choices)
            choice.Refresh();

        foreach (CardColorViewModel color in Colors)
            color.Refresh();

        Heat.Refresh();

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

    private void ShareStyle()
    {
        StyleShared?.Invoke(Style);
        _isStyleShared = true;
        OnPropertyChanged(nameof(ShareStyleText));
    }

    private static string GetColorSetName(ColorSet set) => set switch
    {
        ColorSet.Theme => LanguageResources.StyleColorsTheme,
        ColorSet.Vivid => LanguageResources.StyleColorsVivid,
        ColorSet.Pastel => LanguageResources.StyleColorsPastel,
        ColorSet.Ocean => LanguageResources.StyleColorsOcean,
        ColorSet.Sunset => LanguageResources.StyleColorsSunset,
        _ => LanguageResources.StyleColorsOne
    };

    /// <summary>
    /// Checks whether this PC provides a reading.
    /// </summary>
    internal bool CanRead(HardwarePart part, CardInfo info) => Readings.CanRead(part, info);

    /// <summary>
    /// Gets the name of something that a card can show.
    /// </summary>
    internal string GetInfoName(HardwarePart part, CardInfo info) => PartReadings.GetInfoName(part, info, Settings);
}
