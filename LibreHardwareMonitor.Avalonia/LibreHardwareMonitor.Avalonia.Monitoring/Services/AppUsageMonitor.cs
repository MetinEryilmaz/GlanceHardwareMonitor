// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Globalization;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// Measures what each running app uses on a background task. Runs only while <see cref="IsActive"/> is set.
/// </summary>
public sealed class AppUsageMonitor : IAsyncDisposable
{
    /// <summary>
    /// The time between two readings.
    /// </summary>
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(3);

    private readonly CancellationTokenSource _cancellation = new();
    private readonly SemaphoreSlim _activated = new(0, 1);

    private Task _worker;
    private volatile bool _isActive;

    /// <summary>
    /// Raised on a background thread for each reading.
    /// </summary>
    public event Action<AppUsageSnapshot> SnapshotAvailable;

    /// <summary>
    /// Whether the breakdown is available on this operating system.
    /// </summary>
    public static bool IsSupported => OperatingSystem.IsWindows();

    /// <summary>
    /// Whether readings are taken. Set this while a view that shows them is visible.
    /// </summary>
    public bool IsActive
    {
        get { return _isActive; }
        set
        {
            if (_isActive == value)
                return;

            _isActive = value;

            if (value && _activated.CurrentCount == 0)
                _activated.Release();
        }
    }

    /// <summary>
    /// Starts the background task. Does nothing on other operating systems.
    /// </summary>
    public void Start()
    {
        if (IsSupported)
            _worker ??= Task.Run(() => RunAsync(_cancellation.Token));
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await _cancellation.CancelAsync().ConfigureAwait(false);

        if (_worker != null)
            await _worker.ConfigureAwait(false);

        _cancellation.Dispose();
        _activated.Dispose();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            using AppUsageSampler sampler = new();

            while (true)
            {
                while (!_isActive)
                    await _activated.WaitAsync(cancellationToken).ConfigureAwait(false);

                SnapshotAvailable?.Invoke(sampler.Sample());

                await Task.Delay(sampler.HasLoad ? Interval : TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Trace.TraceError("The app breakdown stopped: {0}", exception);
        }
    }
}

/// <summary>
/// Takes single readings of the running apps. Not safe for use from several threads at once.
/// </summary>
internal sealed class AppUsageSampler : IDisposable
{
    /// <summary>
    /// The folder where Unity editors with the memory plug-in write how much memory they use.
    /// </summary>
    private static readonly string UnityShareFolder = Path.Combine(Path.GetTempPath(), "EditorMemoryCleaner");

    /// <summary>
    /// The age at which a number written by an editor no longer counts.
    /// </summary>
    private static readonly TimeSpan UnityShareIsFresh = TimeSpan.FromMinutes(2);

    private readonly WindowsProcessTable _table = new();
    private readonly WindowsPerformanceCounters _counters = new();
    private readonly AppClassifier _classifier = new();
    private readonly Dictionary<(int ProcessId, string Engine), double> _graphicsLoad = new();

    private Dictionary<int, KnownProcess> _known = new();
    private long _lastReading;

    /// <summary>
    /// Whether the last reading includes processor and graphics load. These compare two readings.
    /// </summary>
    public bool HasLoad { get; private set; }

    /// <summary>
    /// Takes a reading.
    /// </summary>
    /// <returns>The apps and what they use.</returns>
    public AppUsageSnapshot Sample()
    {
        IReadOnlyList<ProcessSample> processes = _table.Read();
        bool hasGraphics = _counters.Read(_graphicsLoad, out double? processorClock);
        (long total, long available) = WindowsProcessTable.GetMemory();

        long now = Stopwatch.GetTimestamp();
        HasLoad = _lastReading != 0;

        double availableTime = HasLoad ? Stopwatch.GetElapsedTime(_lastReading, now).Ticks * (double)Environment.ProcessorCount : 0;
        _lastReading = now;

        Dictionary<int, KnownProcess> known = new(processes.Count);
        Dictionary<int, ProcessSample> byId = new(processes.Count);

        foreach (ProcessSample process in processes)
            byId[process.Id] = process;

        foreach (ProcessSample process in processes)
            Identify(process, byId, known);

        ILookup<int, KeyValuePair<(int ProcessId, string Engine), double>> graphics = _graphicsLoad.ToLookup(load => load.Key.ProcessId);
        Dictionary<string, GroupBuilder> groups = new();
        long appMemory = 0;

        foreach (ProcessSample process in processes)
        {
            KnownProcess current = known[process.Id];

            double processor = availableTime > 0 && current.ProcessorTime >= 0
                ? Math.Clamp((process.ProcessorTime - current.ProcessorTime) * 100 / availableTime, 0, 100)
                : 0;

            current.ProcessorTime = process.ProcessorTime;

            long? unused = current.Identity.IsUnityEditor && ReadUnityUsage(process.Id) is { } used
                ? Math.Max(0, process.PrivateWorkingSet - used)
                : null;

            appMemory += process.PrivateWorkingSet;

            if (!groups.TryGetValue(current.Identity.GroupKey, out GroupBuilder group))
                groups[current.Identity.GroupKey] = group = new GroupBuilder(current.Identity);

            group.Add(process, current.Identity, unused, processor, hasGraphics ? graphics[process.Id] : null);
        }

        List<AppUsageGroup> result = groups.Values.Select(group => group.Build()).ToList();
        long shared = total - available - appMemory;

        if (shared > 0)
        {
            result.Add(new AppUsageGroup("shared",
                LanguageResources.AppsShared,
                AppGroupKind.Shared,
                new AppUsageValues(shared, null, 0, 0, null),
                Array.Empty<AppUsageEntry>()));
        }

        result.Sort((first, second) => second.Usage.InMemory.CompareTo(first.Usage.InMemory));
        _known = known;

        return new AppUsageSnapshot(DateTime.Now, total, total - available, processorClock, result);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _counters.Dispose();
        _table.Dispose();
    }

    /// <summary>
    /// Finds the place of a process and of the processes that started it.
    /// </summary>
    private KnownProcess Identify(ProcessSample process, Dictionary<int, ProcessSample> byId, Dictionary<int, KnownProcess> known)
    {
        if (known.TryGetValue(process.Id, out KnownProcess current))
            return current;

        // The place never changes while a process runs. Windows can give its number to a new process later.
        if (_known.TryGetValue(process.Id, out current) && current.Created == process.Created)
        {
            known[process.Id] = current;
            return current;
        }

        // Skip a parent that is younger, because its number was reused after the real parent ended.
        AppIdentity parent = byId.TryGetValue(process.ParentId, out ProcessSample started) &&
                             started.Id != process.Id &&
                             started.Created <= process.Created
            ? Identify(started, byId, known).Identity
            : null;

        current = new KnownProcess(process.Created, _classifier.Classify(process, parent));
        known[process.Id] = current;

        return current;
    }

    /// <summary>
    /// Reads how much memory a Unity editor reports as in use.
    /// </summary>
    /// <param name="processId">The process identifier of the editor.</param>
    /// <returns>The bytes in use. A null value indicates that this editor reports nothing.</returns>
    private static long? ReadUnityUsage(int processId)
    {
        try
        {
            string file = Path.Combine(UnityShareFolder, processId.ToString(CultureInfo.InvariantCulture) + ".txt");

            if (DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < UnityShareIsFresh &&
                long.TryParse(File.ReadAllText(file), NumberStyles.None, CultureInfo.InvariantCulture, out long used))
            {
                return used;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The editor closed or is writing the file at this moment.
        }

        return null;
    }

    /// <summary>
    /// What stays known about a process between two readings.
    /// </summary>
    private sealed class KnownProcess(long created, AppIdentity identity)
    {
        public long Created { get; } = created;

        public AppIdentity Identity { get; } = identity;

        /// <summary>
        /// The processor time at the previous reading. A negative value indicates that there was none.
        /// </summary>
        public long ProcessorTime { get; set; } = -1;
    }

    /// <summary>
    /// Adds up the usage of several processes.
    /// </summary>
    private sealed class UsageSum
    {
        private readonly Dictionary<string, double> _engines = new();

        private long _inMemory;
        private long? _unused;
        private long _reserved;
        private double _processor;
        private bool _hasGraphics;

        public void Add(ProcessSample process, long? unused, double processor, IEnumerable<KeyValuePair<(int ProcessId, string Engine), double>> graphics)
        {
            _inMemory += process.PrivateWorkingSet;
            _reserved += Math.Max(0, process.Committed - process.PrivateWorkingSet);
            _processor += processor;

            if (unused != null)
                _unused = (_unused ?? 0) + unused;

            if (graphics == null)
                return;

            _hasGraphics = true;

            foreach (KeyValuePair<(int ProcessId, string Engine), double> load in graphics)
                _engines[load.Key.Engine] = _engines.GetValueOrDefault(load.Key.Engine) + load.Value;
        }

        // The engines work side by side, so the busiest one counts, as in the Windows Task Manager.
        public AppUsageValues Build() => new(_inMemory,
            _unused,
            _reserved,
            _processor,
            _hasGraphics ? Math.Min(100, _engines.Values.DefaultIfEmpty().Max()) : null);
    }

    /// <summary>
    /// Collects the apps of a group.
    /// </summary>
    private sealed class GroupBuilder(AppIdentity identity)
    {
        private readonly UsageSum _sum = new();
        private readonly Dictionary<string, (AppIdentity Identity, UsageSum Sum, List<AppUsageProcess> Processes)> _apps = new();

        public void Add(ProcessSample process,
            AppIdentity app,
            long? unused,
            double processor,
            IEnumerable<KeyValuePair<(int ProcessId, string Engine), double>> graphics)
        {
            if (!_apps.TryGetValue(app.AppKey, out var entry))
                _apps[app.AppKey] = entry = (app, new UsageSum(), new List<AppUsageProcess>());

            UsageSum single = new();
            single.Add(process, unused, processor, graphics);
            entry.Processes.Add(new AppUsageProcess(process.Id, process.Created, process.Name, app.CanRelease, single.Build()));

            entry.Sum.Add(process, unused, processor, graphics);
            _sum.Add(process, unused, processor, graphics);
        }

        public AppUsageGroup Build()
        {
            List<AppUsageEntry> apps = _apps.Values
                .Select(app => new AppUsageEntry(app.Identity.AppKey,
                    app.Identity.AppName,
                    app.Identity.StartedBy,
                    app.Sum.Build(),
                    app.Processes.OrderByDescending(process => process.Usage.InMemory).ToList()))
                .OrderByDescending(app => app.Usage.InMemory)
                .ToList();

            return new AppUsageGroup(identity.GroupKey, identity.GroupName, identity.Kind, _sum.Build(), apps);
        }
    }
}
