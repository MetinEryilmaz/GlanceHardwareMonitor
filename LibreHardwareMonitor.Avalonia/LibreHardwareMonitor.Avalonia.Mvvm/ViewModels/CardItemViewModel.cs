// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// A switch for one reading of a part.
/// </summary>
public sealed class CardInfoViewModel : ObservableObject
{
    private readonly CardSurfaceViewModel _surface;
    private readonly HardwarePart _part;
    private readonly CardInfo _info;

    /// <summary>
    /// Creates a switch.
    /// </summary>
    internal CardInfoViewModel(CardSurfaceViewModel surface, HardwarePart part, CardInfo info)
    {
        _surface = surface;
        _part = part;
        _info = info;
    }

    /// <summary>Gets the name of the reading.</summary>
    public string Name => _surface.GetInfoName(_part, _info);

    /// <summary>Gets the name together with the part, for screen readers.</summary>
    public string FullName => $"{PartReadings.GetName(_part)}: {Name}";

    /// <summary>Gets whether this PC provides the reading at the moment.</summary>
    public bool IsReadable => _surface.CanRead(_part, _info);

    /// <summary>Gets or sets whether the reading is shown.</summary>
    public bool IsShown
    {
        get { return _surface.Settings.GetInfo(_part).HasFlag(_info); }
        set
        {
            if (value != IsShown)
                _surface.Change(_surface.Settings.WithInfo(_part, _surface.Settings.GetInfo(_part) ^ _info));
        }
    }

    /// <summary>
    /// Shows the current name and state.
    /// </summary>
    internal void Refresh()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(FullName));
        OnPropertyChanged(nameof(IsShown));
        RefreshReadable();
    }

    /// <summary>
    /// Shows whether the reading exists.
    /// </summary>
    internal void RefreshReadable() => OnPropertyChanged(nameof(IsReadable));
}

/// <summary>
/// The options of one part.
/// </summary>
public sealed class CardItemViewModel : ObservableObject
{
    private readonly CardSurfaceViewModel _surface;
    private IReadOnlyList<CardInfoViewModel> _infos = [];
    private CardInfo _available;

    /// <summary>
    /// Creates the options.
    /// </summary>
    internal CardItemViewModel(CardSurfaceViewModel surface, PartSwitchViewModel part)
    {
        _surface = surface;
        Switch = part;

        MoveUpCommand = new RelayCommand(() => Move(-1), () => Index > 0);
        MoveDownCommand = new RelayCommand(() => Move(1), () => Index < _surface.Settings.Items.Count - 1);
    }

    /// <summary>Gets the switch that shows or hides the part.</summary>
    public PartSwitchViewModel Switch { get; }

    /// <summary>Gets the switches for the readings.</summary>
    public IReadOnlyList<CardInfoViewModel> Infos
    {
        get { return _infos; }
        private set { SetProperty(ref _infos, value); }
    }

    /// <summary>Gets the command that moves the part towards the start.</summary>
    public IRelayCommand MoveUpCommand { get; }

    /// <summary>Gets the command that moves the part towards the end.</summary>
    public IRelayCommand MoveDownCommand { get; }

    /// <summary>Gets the name of the first button for screen readers.</summary>
    public string MoveUpText => $"{Switch.Name}: {LanguageResources.ItemsMoveUp}";

    /// <summary>Gets the name of the second button for screen readers.</summary>
    public string MoveDownText => $"{Switch.Name}: {LanguageResources.ItemsMoveDown}";

    private int Index => _surface.Settings.Items.TakeWhile(item => item.Part != Switch.Part).Count();

    /// <summary>
    /// Shows the current names and states.
    /// </summary>
    internal void Refresh()
    {
        OnPropertyChanged(nameof(MoveUpText));
        OnPropertyChanged(nameof(MoveDownText));
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();

        // Each detail level offers other readings.
        CardInfo available = _surface.Settings.GetAvailableInfo(Switch.Part);

        if (available != _available)
        {
            _available = available;
            Infos = Enum.GetValues<CardInfo>()
                .Where(info => info != CardInfo.None && available.HasFlag(info))
                .Select(info => new CardInfoViewModel(_surface, Switch.Part, info))
                .ToArray();
        }

        foreach (CardInfoViewModel info in Infos)
            info.Refresh();
    }

    private void Move(int steps) => _surface.Change(_surface.Settings.WithMoved(Switch.Part, steps));
}
