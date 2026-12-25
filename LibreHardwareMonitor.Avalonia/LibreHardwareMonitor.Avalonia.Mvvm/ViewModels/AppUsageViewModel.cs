// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Avalonia.Monitoring.Services;
using LibreHardwareMonitor.Avalonia.Mvvm.Formatting;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// A row of the app breakdown: a group, an app or a process.
/// </summary>
public sealed class AppUsageRowViewModel : ObservableObject
{
    private string _name;
    private string _details;
    private string _memory;
    private string _unused;
    private string _reserved;
    private string _processor;
    private string _graphics;
    private string _color;
    private bool _hasUnused;
    private bool _canExpand;
    private bool _isExpanded;
    private bool _canRelease;
    private string _releaseName;
    private string _releaseToolTip;

    /// <summary>
    /// Creates a row.
    /// </summary>
    /// <param name="key">The identifier of the row.</param>
    /// <param name="level">The depth: 0 for a group, 1 for an app and 2 for a process.</param>
    /// <param name="toggle">The action that opens or closes the row.</param>
    internal AppUsageRowViewModel(string key, int level, Action<AppUsageRowViewModel> toggle)
    {
        Key = key;
        Level = level;
        ToggleCommand = new RelayCommand(() => toggle(this), () => CanExpand);
    }

    /// <summary>Gets the identifier of the row.</summary>
    public string Key { get; }

    /// <summary>Gets the depth: 0 for a group, 1 for an app and 2 for a process.</summary>
    public int Level { get; }

    /// <summary>Gets whether the row is a group.</summary>
    public bool IsGroup => Level == 0;

    /// <summary>Gets whether the row is an app within a group.</summary>
    public bool IsApp => Level == 1;

    /// <summary>Gets whether the row is a single process.</summary>
    public bool IsProcess => Level == 2;

    /// <summary>Gets the command that opens or closes the row.</summary>
    public IRelayCommand ToggleCommand { get; }

    /// <summary>Gets the display name.</summary>
    public string Name
    {
        get { return _name; }
        private set { SetProperty(ref _name, value); }
    }

    /// <summary>Gets the small text under the name. A null value indicates that there is none.</summary>
    public string Details
    {
        get { return _details; }
        private set { SetProperty(ref _details, value); }
    }

    /// <summary>Gets the memory in RAM.</summary>
    public string Memory
    {
        get { return _memory; }
        private set { SetProperty(ref _memory, value); }
    }

    /// <summary>Gets the memory in RAM that is held without use.</summary>
    public string Unused
    {
        get { return _unused; }
        private set { SetProperty(ref _unused, value); }
    }

    /// <summary>Gets whether a large part of the memory is unused.</summary>
    public bool HasMuchUnused
    {
        get { return _hasUnused; }
        private set { SetProperty(ref _hasUnused, value); }
    }

    /// <summary>Gets the memory that is promised but not in RAM.</summary>
    public string Reserved
    {
        get { return _reserved; }
        private set { SetProperty(ref _reserved, value); }
    }

    /// <summary>Gets the processor load.</summary>
    public string Processor
    {
        get { return _processor; }
        private set { SetProperty(ref _processor, value); }
    }

    /// <summary>Gets the graphics load.</summary>
    public string Graphics
    {
        get { return _graphics; }
        private set { SetProperty(ref _graphics, value); }
    }

    /// <summary>Gets the colour of the group as a hexadecimal value.</summary>
    public string Color
    {
        get { return _color; }
        private set { SetProperty(ref _color, value); }
    }

    /// <summary>Gets whether there are rows below this one.</summary>
    public bool CanExpand
    {
        get { return _canExpand; }
        private set
        {
            if (SetProperty(ref _canExpand, value))
                ToggleCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>Gets whether the rows below this one are shown.</summary>
    public bool IsExpanded
    {
        get { return _isExpanded; }
        private set { SetProperty(ref _isExpanded, value); }
    }

    /// <summary>Gets whether the memory of the row can be released.</summary>
    public bool CanRelease
    {
        get { return _canRelease; }
        private set { SetProperty(ref _canRelease, value); }
    }

    /// <summary>Gets the name of the button that releases the memory.</summary>
    public string ReleaseName
    {
        get { return _releaseName; }
        private set { SetProperty(ref _releaseName, value); }
    }

    /// <summary>Gets the explanation of the button that releases the memory.</summary>
    public string ReleaseToolTip
    {
        get { return _releaseToolTip; }
        private set { SetProperty(ref _releaseToolTip, value); }
    }

    /// <summary>Gets the processes whose memory can be released.</summary>
    internal IReadOnlyList<AppUsageProcess> ReleasableProcesses { get; private set; } = [];

    /// <summary>
    /// Shows new data.
    /// </summary>
    internal void Update(AppUsageRow row)
    {
        Name = row.Name;
        Details = row.Details;
        Color = row.Color;
        CanExpand = row.CanExpand;
        IsExpanded = row.IsExpanded;
        ReleasableProcesses = row.ReleasableProcesses;
        CanRelease = ReleasableProcesses.Count > 0;
        ReleaseName = string.Format(CultureInfo.CurrentCulture, LanguageResources.AppsReleaseNameFormat, Name);
        ReleaseToolTip = string.Format(CultureInfo.CurrentCulture, LanguageResources.AppsReleaseToolTipFormat, Name);
        Memory = DashboardFormatter.Size(row.Usage.InMemory);
        Unused = DashboardFormatter.Size(row.Usage.Unused);
        HasMuchUnused = row.Usage.Unused > 1024L * 1024 * 1024;

        // Shared memory belongs to no process, so it has no load and nothing reserved.
        Reserved = row.IsShared ? DashboardFormatter.Missing : DashboardFormatter.Size(row.Usage.Reserved);
        Processor = row.IsShared ? DashboardFormatter.Missing : DashboardFormatter.Percent(row.Usage.Processor);
        Graphics = row.IsShared ? DashboardFormatter.Missing : DashboardFormatter.Percent(row.Usage.Graphics);
    }
}

/// <summary>
/// The data for one row of the app breakdown.
/// </summary>
internal sealed record AppUsageRow(string Key,
    int Level,
    string Name,
    string Details,
    string Color,
    AppUsageValues Usage,
    bool CanExpand,
    bool IsExpanded,
    bool IsShared,
    IReadOnlyList<AppUsageProcess> ReleasableProcesses);

/// <summary>
/// The breakdown of memory, processor and graphics load by app.
/// </summary>
public sealed class AppUsageViewModel : ObservableObject
{
    private const string WindowsColor = "#9DB4C8";
    private const string OtherColor = "#5F6A75";
    private const double SmallestShare = 0.004;
    private const string SharedColor = "#7F8993";
    private const string OtherKey = "other";

    /// <summary>
    /// The smallest amount that counts as a result.
    /// </summary>
    private const long SmallestRelease = 1024 * 1024;

    /// <summary>
    /// The time after which the result of a release makes room for the explanation again.
    /// </summary>
    private static readonly TimeSpan ReleaseTextIsFresh = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The colours of well-known apps, so that they stay the same between starts.
    /// </summary>
    private static readonly Dictionary<string, string> KnownColors = new()
    {
        ["unity"] = "#74B9FF",
        ["claude"] = "#C3B1FF",
        ["opera"] = "#7FD6C2",
        ["discord"] = "#5F8FD9",
        ["steam"] = "#F29CC3"
    };

    /// <summary>
    /// The colours for other apps. Leaves out orange, which marks hot parts.
    /// </summary>
    private static readonly string[] FreeColors = { "#F2D06B", "#A5D86A", "#4FD1C5", "#E3A6F0", "#7E9CC0", "#8CA4FF", "#C9B79C", "#6FBF8B" };

    private readonly int _maximumGroups;
    private readonly HashSet<string> _expanded = new();
    private readonly Dictionary<string, string> _colors = new();

    private List<string> _order = new();
    private AppUsageSnapshot _latest;
    private string _memoryText;
    private string _releaseText;
    private DateTime _released;
    private IReadOnlyList<StackedBarSegment> _segments = Array.Empty<StackedBarSegment>();

    /// <summary>
    /// Creates an empty breakdown.
    /// </summary>
    /// <param name="maximumGroups">The number of groups to show. The rest is summed up in one row.</param>
    public AppUsageViewModel(int maximumGroups = int.MaxValue)
    {
        _maximumGroups = maximumGroups;
        ReleaseCommand = new AsyncRelayCommand<AppUsageRowViewModel>(ReleaseAsync);
    }

    /// <summary>Gets whether the breakdown is available on this operating system.</summary>
    public bool IsSupported => AppUsageMonitor.IsSupported;

    /// <summary>Gets the visible rows from top to bottom.</summary>
    public ObservableCollection<AppUsageRowViewModel> Rows { get; } = new();

    /// <summary>Gets how much memory is in use.</summary>
    public string MemoryText
    {
        get { return _memoryText; }
        private set { SetProperty(ref _memoryText, value); }
    }

    /// <summary>Gets the command that releases the memory of a row. Only one release runs at a time.</summary>
    public IAsyncRelayCommand<AppUsageRowViewModel> ReleaseCommand { get; }

    /// <summary>Gets the result of the last release, or an explanation of what a release does.</summary>
    public string ReleaseText
    {
        get { return _releaseText ?? LanguageResources.AppsReleaseNote; }
        private set { SetProperty(ref _releaseText, value); }
    }

    /// <summary>Gets the parts of the memory bar.</summary>
    public IReadOnlyList<StackedBarSegment> Segments
    {
        get { return _segments; }
        private set { SetProperty(ref _segments, value); }
    }

    /// <summary>
    /// Shows a new reading.
    /// </summary>
    /// <param name="snapshot">The reading.</param>
    public void Apply(AppUsageSnapshot snapshot)
    {
        _latest = snapshot;
        Refresh();
    }

    /// <summary>
    /// Shows the latest reading again, for example after a row was opened.
    /// </summary>
    public void Refresh()
    {
        if (!ReleaseCommand.IsRunning && DateTime.UtcNow - _released > ReleaseTextIsFresh)
            _releaseText = null;

        OnPropertyChanged(nameof(ReleaseText));

        if (_latest == null)
            return;

        const double gigabyte = 1024 * 1024 * 1024;
        List<(AppUsageGroup Group, string Color)> groups = SelectGroups();
        List<AppUsageRow> rows = new();
        List<StackedBarSegment> segments = new();
        double smallShares = 0;

        foreach ((AppUsageGroup group, string color) in groups)
        {
            AddRows(rows, group, color);

            if (_latest.TotalMemory == 0)
                continue;

            double share = (double)group.Usage.InMemory / _latest.TotalMemory;

            // Parts too thin to see are drawn as one.
            if (share < SmallestShare)
            {
                smallShares += share;
                continue;
            }

            if (group.Kind == AppGroupKind.Shared && smallShares > 0)
            {
                segments.Add(new StackedBarSegment(smallShares, 0, OtherColor));
                smallShares = 0;
            }

            segments.Add(new StackedBarSegment(share, (double)(group.Usage.Unused ?? 0) / _latest.TotalMemory, color));
        }

        MemoryText = string.Format(CultureInfo.CurrentCulture, LanguageResources.AppsMemoryFormat, _latest.UsedMemory / gigabyte, _latest.TotalMemory / gigabyte);
        Segments = segments;

        DashboardViewModel.Synchronize(Rows, rows, row => row.Key, row => row.Key, row => new AppUsageRowViewModel(row.Key, row.Level, Toggle),
            (row, data) => row.Update(data));
    }

    private void Toggle(AppUsageRowViewModel row)
    {
        if (!_expanded.Remove(row.Key))
            _expanded.Add(row.Key);

        Refresh();
    }

    private async Task ReleaseAsync(AppUsageRowViewModel row)
    {
        // The name of an app can end with the number of its processes, which can change until the end.
        string name = row.Name;

        ReleaseText = string.Format(CultureInfo.CurrentCulture, LanguageResources.AppsReleasingFormat, name);

        MemoryReleaseResult result = await MemoryReleaser.ReleaseAsync(row.ReleasableProcesses);
        string format = result switch
        {
            { Processes: 0, Denied: > 0 } => LanguageResources.AppsReleaseDeniedFormat,
            { Released: < SmallestRelease } => LanguageResources.AppsReleasedNothingFormat,
            { Denied: > 0 } => LanguageResources.AppsReleasedPartlyFormat,
            _ => LanguageResources.AppsReleasedFormat
        };

        _released = DateTime.UtcNow;
        ReleaseText = string.Format(CultureInfo.CurrentCulture, format, name, DashboardFormatter.Size(result.Released), result.Denied);
    }

    /// <summary>
    /// Picks the largest groups and sums up the rest.
    /// </summary>
    private List<(AppUsageGroup Group, string Color)> SelectGroups()
    {
        List<AppUsageGroup> groups = Order(_latest.Groups.Where(group => group.Kind != AppGroupKind.Shared).ToList());
        List<(AppUsageGroup, string)> result = groups.Take(_maximumGroups).Select(group => (group, GetColor(group))).ToList();

        if (groups.Count > _maximumGroups)
        {
            List<AppUsageGroup> rest = groups.Skip(_maximumGroups).ToList();

            // Groups that did not make it become the apps of the last group.
            List<AppUsageEntry> apps = rest
                .Select(group => new AppUsageEntry($"{OtherKey}/{group.Key}", group.Name, null, group.Usage, group.Apps.SelectMany(app => app.Processes).ToList()))
                .ToList();

            result.Add((new AppUsageGroup(OtherKey, LanguageResources.AppsOther, AppGroupKind.App, Sum(rest), apps), OtherColor));
        }

        result.AddRange(_latest.Groups.Where(group => group.Kind == AppGroupKind.Shared).Select(group => (group, SharedColor)));

        return result;
    }

    /// <summary>
    /// Sorts groups by memory. Swaps neighbours only for a clear difference, so that rows do not jump back and forth.
    /// </summary>
    private List<AppUsageGroup> Order(List<AppUsageGroup> groups)
    {
        const double clearDifference = 1.05;

        Dictionary<string, int> previous = _order.Select((key, index) => (key, index)).ToDictionary(item => item.key, item => item.index);

        List<AppUsageGroup> ordered = groups
            .Where(group => previous.ContainsKey(group.Key))
            .OrderBy(group => previous[group.Key])
            .Concat(groups.Where(group => !previous.ContainsKey(group.Key)).OrderByDescending(group => group.Usage.InMemory))
            .ToList();

        for (int index = 1; index < ordered.Count; index++)
        {
            for (int place = index; place > 0 && ordered[place].Usage.InMemory > ordered[place - 1].Usage.InMemory * clearDifference; place--)
                (ordered[place - 1], ordered[place]) = (ordered[place], ordered[place - 1]);
        }

        _order = ordered.Select(group => group.Key).ToList();

        return ordered;
    }

    private string GetColor(AppUsageGroup group)
    {
        if (group.Kind == AppGroupKind.Windows)
            return WindowsColor;

        if (KnownColors.TryGetValue(group.Key, out string color) || _colors.TryGetValue(group.Key, out color))
            return color;

        return _colors[group.Key] = FreeColors[_colors.Count % FreeColors.Length];
    }

    private void AddRows(List<AppUsageRow> rows, AppUsageGroup group, string color)
    {
        // A group with one app and one process has nothing more to show.
        bool canExpand = group.Apps.Count > 1 || (group.Apps.Count == 1 && group.Apps[0].Processes.Count > 1);
        bool isExpanded = canExpand && _expanded.Contains(group.Key);

        // The last group holds unrelated apps. Releasing all of them at once would be a surprise.
        AppUsageProcess[] releasable = group.Key == OtherKey ? [] : group.Apps.SelectMany(app => GetReleasable(app.Processes)).ToArray();

        rows.Add(new AppUsageRow(group.Key, 0, group.Name, null, color, group.Usage, canExpand, isExpanded, group.Kind == AppGroupKind.Shared, releasable));

        if (!isExpanded)
            return;

        foreach (AppUsageEntry app in group.Apps)
        {
            bool canExpandApp = app.Processes.Count > 1;
            bool isAppExpanded = canExpandApp && _expanded.Contains(app.Key);

            rows.Add(new AppUsageRow(app.Key,
                1,
                canExpandApp ? string.Format(CultureInfo.CurrentCulture, LanguageResources.AppsCountFormat, app.Name, app.Processes.Count) : app.Name,
                app.StartedBy == null ? null : string.Format(CultureInfo.CurrentCulture, LanguageResources.AppsStartedByFormat, app.StartedBy),
                color,
                app.Usage,
                canExpandApp,
                isAppExpanded,
                false,
                GetReleasable(app.Processes)));

            if (!isAppExpanded)
                continue;

            foreach (AppUsageProcess process in app.Processes)
            {
                rows.Add(new AppUsageRow($"{app.Key}/{process.Id}",
                    2,
                    string.Format(CultureInfo.CurrentCulture, LanguageResources.AppsProcessFormat, process.Name, process.Id),
                    null,
                    color,
                    process.Usage,
                    false,
                    false,
                    false,
                    GetReleasable([process])));
            }
        }
    }

    private static AppUsageProcess[] GetReleasable(IEnumerable<AppUsageProcess> processes) => processes.Where(process => process.CanRelease).ToArray();

    private static AppUsageValues Sum(List<AppUsageGroup> groups)
    {
        return new AppUsageValues(groups.Sum(group => group.Usage.InMemory),
            groups.Any(group => group.Usage.Unused != null) ? groups.Sum(group => group.Usage.Unused ?? 0) : null,
            groups.Sum(group => group.Usage.Reserved),
            groups.Sum(group => group.Usage.Processor),
            groups.Max(group => group.Usage.Graphics));
    }
}
