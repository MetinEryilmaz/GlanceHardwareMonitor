// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text.RegularExpressions;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Formatting;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Mvvm.ViewModels;

/// <summary>
/// Collects the readings of the last minute and writes them on the cards of the overlay and the widgets.
/// </summary>
internal sealed partial class PartReadings
{
    /// <summary>
    /// The text for frames per second that could not be read.
    /// </summary>
    private const string NoFrames = "--";

    /// <summary>
    /// The smallest speed that fills the network graph. Keeps tiny background traffic from looking busy.
    /// </summary>
    private const float NetworkFullScale = 1024 * 1024;

    private static readonly HardwareReadings NoReadings = new(DateTime.MinValue, null, null, null, null, null);

    private readonly Dictionary<HardwarePart, List<GraphSample>> _history = Enum.GetValues<HardwarePart>().ToDictionary(part => part, _ => new List<GraphSample>());

    private HardwareReadings _hardware = NoReadings;
    private GameSnapshot _game = GameSnapshot.None;
    private AppUsageSnapshot _apps;

    /// <summary>Gets or sets the unit for all temperatures.</summary>
    public TemperatureUnit TemperatureUnit { get; set; }

    /// <summary>
    /// Creates the same readings with an example game, for a preview without a running game.
    /// </summary>
    public PartReadings WithExampleGame()
    {
        PartReadings example = new() { _hardware = _hardware, _game = new GameSnapshot(0, 142), _apps = _apps, TemperatureUnit = TemperatureUnit };

        foreach ((HardwarePart part, List<GraphSample> samples) in _history)
            example._history[part].AddRange(samples);

        List<GraphSample> frames = example._history[HardwarePart.Frames];
        frames.Clear();

        for (int second = 60; second > 0; second--)
        {
            float value = 138 + 9 * MathF.Sin(second / 3f) - (second % 23 == 0 ? 32 : 0);
            frames.Add(new GraphSample(DateTime.Now.AddSeconds(-second), value, null));
        }

        frames.Add(new GraphSample(DateTime.Now, 142, null));

        return example;
    }

    /// <summary>
    /// Adds a reading of the hardware.
    /// </summary>
    public void Add(HardwareReadings hardware)
    {
        // A repeated snapshot only refreshes the texts.
        if (hardware.Time > _hardware.Time)
        {
            Record(HardwarePart.Processor, hardware.Time, hardware.Processor?.Load, hardware.Processor?.Temperature);
            Record(HardwarePart.Graphics, hardware.Time, hardware.Graphics?.Load, hardware.Graphics?.Temperature);
            Record(HardwarePart.VideoMemory, hardware.Time, Share(hardware.Graphics?.MemoryUsed, hardware.Graphics?.MemoryTotal), hardware.Graphics?.MemoryTemperature);
            Record(HardwarePart.Memory, hardware.Time, Share(hardware.Memory?.Used, hardware.Memory?.Total), null);
            Record(HardwarePart.Storage, hardware.Time, hardware.Drive?.Activity, hardware.Drive?.Temperature);
            Record(HardwarePart.Network, hardware.Time, hardware.Network?.Download, null);
            Record(HardwarePart.Power, hardware.Time, GetPower(hardware), null);
        }

        _hardware = hardware;
    }

    /// <summary>
    /// Adds a reading of the running game.
    /// </summary>
    public void Add(GameSnapshot game)
    {
        if (game.ProcessId != _game.ProcessId)
            _history[HardwarePart.Frames].Clear();

        _game = game;

        if (game.FramesPerSecond is { } framesPerSecond)
            Record(HardwarePart.Frames, DateTime.Now, (float)framesPerSecond, null);
    }

    /// <summary>
    /// Adds a reading of the running apps.
    /// </summary>
    public void Add(AppUsageSnapshot apps)
    {
        _apps = apps;
    }

    /// <summary>
    /// Writes the current readings of a part.
    /// </summary>
    public PartCardContent CreateContent(HardwarePart part, CardSettings settings)
    {
        CardInfo shown = settings.GetInfo(part);
        string device = settings.Labels == PartLabelStyle.Devices ? GetDeviceName(part) : null;

        PartCardContent content = new()
        {
            Label = device ?? GetName(part),
            ShortLabel = device ?? GetShortName(part),
            HasLabel = shown.HasFlag(CardInfo.Label),
            HasGraph = shown.HasFlag(CardInfo.Graph)
        };

        CardInfo[] infos = Enum.GetValues<CardInfo>()
            .Where(info => info is not (CardInfo.None or CardInfo.Label or CardInfo.Graph or CardInfo.Apps) && shown.HasFlag(info) && GetText(part, info, settings) != null)
            .ToArray();

        if (settings is TaskbarSettings { Graph: TaskbarGraph.History } && content.HasGraph)
            content = content with { Samples = GetSamples(part, false) };

        if (settings is TaskbarSettings || settings.Detail == CardDetail.Compact)
            return content with { Numbers = CreateNumbers(part, infos, settings), Fill = GetFill(part) };

        return settings.Detail == CardDetail.Standard
            ? CreateStandard(part, infos, settings, content)
            : CreateDetailed(part, infos, settings, content);
    }

    /// <summary>
    /// Gets the name of a part.
    /// </summary>
    public static string GetName(HardwarePart part) => part switch
    {
        HardwarePart.Frames => "FPS",
        HardwarePart.Processor => LanguageResources.CardProcessor,
        HardwarePart.Graphics => LanguageResources.CardGraphics,
        HardwarePart.VideoMemory => "VRAM",
        HardwarePart.Memory => "RAM",
        HardwarePart.Storage => LanguageResources.PartStorage,
        HardwarePart.Network => LanguageResources.CardNetwork,
        _ => LanguageResources.MetricPower
    };

    /// <summary>
    /// Gets the name of something that a card can show.
    /// </summary>
    public static string GetInfoName(HardwarePart part, CardInfo info, CardSettings settings) => info switch
    {
        CardInfo.Label => LanguageResources.ItemsLabel,
        CardInfo.Frames => "FPS",
        CardInfo.Average => LanguageResources.ItemsAverage,
        CardInfo.Lowest => LanguageResources.OverlayLowest,
        CardInfo.FrameTime => LanguageResources.ItemsFrameTime,
        CardInfo.Temperature => LanguageResources.ItemsTemperature,
        CardInfo.HotSpot => LanguageResources.MetricHotSpot,
        CardInfo.Load => LanguageResources.MetricLoad,
        CardInfo.Used when part == HardwarePart.Storage => LanguageResources.OverlayFull,
        CardInfo.Used => LanguageResources.OverlayUsed,
        CardInfo.Share => GetFormat(part, settings) == AmountFormat.Percent ? LanguageResources.ItemsAmount : LanguageResources.ItemsPercent,
        CardInfo.Free => LanguageResources.OverlayFree,
        CardInfo.Clock => LanguageResources.MetricClock,
        CardInfo.Power when part == HardwarePart.Power => LanguageResources.OverlayTotal,
        CardInfo.Power => LanguageResources.MetricPower,
        CardInfo.Fan => LanguageResources.MetricFan,
        CardInfo.Busy => LanguageResources.OverlayBusy,
        CardInfo.Read => LanguageResources.OverlayRead,
        CardInfo.Write => LanguageResources.OverlayWrite,
        CardInfo.Download => LanguageResources.OverlayDown,
        CardInfo.Upload => LanguageResources.OverlayUp,
        CardInfo.ProcessorPower => LanguageResources.CardProcessor,
        CardInfo.GraphicsPower => LanguageResources.CardGraphics,
        CardInfo.Peak => LanguageResources.OverlayPeak,
        CardInfo.Apps => LanguageResources.ItemsApps,
        _ => settings.Detail == CardDetail.Detailed || settings is TaskbarSettings { Graph: TaskbarGraph.History } ? LanguageResources.ItemsGraph : LanguageResources.ItemsBar
    };

    /// <summary>
    /// Checks whether a reading exists. Cards leave out readings without a value.
    /// </summary>
    public bool CanRead(HardwarePart part, CardInfo info) => info is CardInfo.Label or CardInfo.Graph or CardInfo.Apps || GetText(part, info, null) != null;

    /// <summary>
    /// Writes the current use of the RAM or of the graphics memory.
    /// </summary>
    public string GetAmount(HardwarePart part, AmountFormat format)
    {
        return part == HardwarePart.VideoMemory
            ? GetAmount(format, _hardware.Graphics?.MemoryUsed, _hardware.Graphics?.MemoryTotal)
            : GetAmount(format, _hardware.Memory?.Used, _hardware.Memory?.Total);
    }

    private static string GetShortName(HardwarePart part) => part switch
    {
        HardwarePart.Processor => "CPU",
        HardwarePart.Graphics => "GPU",
        HardwarePart.Storage => LanguageResources.PartStorageShort,
        HardwarePart.Network => LanguageResources.PartNetworkShort,
        HardwarePart.Power => LanguageResources.PartPowerShort,
        _ => GetName(part)
    };

    private string GetDeviceName(HardwarePart part) => part switch
    {
        HardwarePart.Processor => _hardware.Processor?.Name,
        HardwarePart.Graphics => ShortenDevice(_hardware.Graphics?.Name),
        HardwarePart.VideoMemory when _hardware.Graphics?.MemoryTotal is { } total =>
            string.Format(CultureInfo.CurrentCulture, "{0:F0} GB VRAM", total / (1024 * 1024 * 1024)),
        HardwarePart.Memory => _hardware.Memory?.Name,
        HardwarePart.Storage => ShortenDevice(_hardware.Drive?.Name),
        HardwarePart.Network => _hardware.Network?.Name,
        _ => null
    };

    /// <summary>
    /// Leaves out the brand and the capacity, for example 970 EVO instead of Samsung SSD 970 EVO 1TB.
    /// </summary>
    private static string ShortenDevice(string name) => name == null ? null : DeviceExtras().Replace(name, string.Empty).Trim();

    [GeneratedRegex(@"^(GeForce|Radeon|Samsung SSD|Samsung|WDC|WD|KINGSTON|Crucial|SanDisk|INTEL SSD) |[ -]\d+(\.\d+)? ?(GB|TB)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DeviceExtras();

    /// <summary>
    /// Writes a card with one large number. The other readings stand under the label.
    /// </summary>
    private PartCardContent CreateStandard(HardwarePart part, CardInfo[] infos, CardSettings settings, PartCardContent content)
    {
        CardInfo main = GetMain(part, infos);
        CardInfo[] others = infos.Where(info => info != main).ToArray();
        string color = settings.Style.GetNumberColor(part, content.HasLabel);
        List<CardNumber> notes = [];

        if (part == HardwarePart.Frames && _game.FramesPerSecond == null)
        {
            // An explanation helps more than another missing number.
            notes.Add(new CardNumber(_game.IsRunning ? LanguageResources.OverlayNoReading : LanguageResources.OverlayNoGame, color));
            others = [];
        }
        else if (main != CardInfo.None && (others.Length == 0 || NeedsName(part, main)))
        {
            notes.Add(new CardNumber(GetMainName(part, main, settings), color));
        }

        notes.AddRange(others.Select(info => new CardNumber(GetNote(part, info, settings), GetColor(part, info, settings, color))));

        return WithLargeNumber(part, main, settings, content, color) with { Notes = notes, Fill = GetFill(part) };
    }

    /// <summary>
    /// Writes a card with a large number, rows and a graph.
    /// </summary>
    private PartCardContent CreateDetailed(HardwarePart part, CardInfo[] infos, CardSettings settings, PartCardContent content)
    {
        CardInfo main = GetMain(part, infos);
        List<CardInfo> rows = infos.Where(info => info != main).ToList();
        string color = settings.Style.GetNumberColor(part, content.HasLabel);
        CardNumber[] notes = [];

        if (settings is WidgetSettings)
        {
            // A widget has room beside the label, which leaves its rows for other readings.
            CardInfo note = rows.FirstOrDefault(info => info is CardInfo.Load or CardInfo.Share || (info == CardInfo.Used && part == HardwarePart.Storage));

            if (rows.Remove(note))
                notes = [new CardNumber(GetNote(part, note, settings), color)];
            else if (NeedsName(part, main) || main == CardInfo.Power)
                notes = [new CardNumber(GetMainName(part, main, settings), color)];
        }
        else if (NeedsName(part, main))
        {
            rows.Insert(0, main);
        }

        // The speeds of the network only differ in their names.
        if (main == CardInfo.Download)
            rows.Insert(0, main);

        List<CardNumber> numbers = rows.Select(info => new CardNumber(GetText(part, info, settings), GetColor(part, info, settings, color), Label: GetRowName(part, info, settings))).ToList();

        if (settings.GetInfo(part).HasFlag(CardInfo.Apps))
            numbers.AddRange(CreateApps(color));

        bool hasLine = infos.Contains(CardInfo.Temperature);

        return WithLargeNumber(part, main, settings, content, color) with
        {
            Notes = notes,
            Rows = numbers,
            Samples = content.HasGraph ? GetSamples(part, hasLine) : null,
            LineName = hasLine ? LanguageResources.OverlayTemperature : null,
            IsLineHot = IsHot(part, CardInfo.Temperature),
            BarName = part switch
            {
                HardwarePart.Frames => "FPS",
                HardwarePart.Processor or HardwarePart.Graphics => LanguageResources.MetricLoad,
                HardwarePart.VideoMemory or HardwarePart.Memory => LanguageResources.OverlayUsed,
                HardwarePart.Storage => LanguageResources.OverlayBusy,
                HardwarePart.Network => LanguageResources.OverlayDown,
                _ => LanguageResources.MetricPower
            }
        };
    }

    private IEnumerable<CardNumber> CreateApps(string color)
    {
        return (_apps?.Groups ?? [])
            .Where(group => group.Kind != AppGroupKind.Shared)
            .Take(3)
            .Select(group => new CardNumber(DashboardFormatter.Size(group.Usage.InMemory), color, Label: group.Name));
    }

    /// <summary>
    /// Writes the numbers of a compact card or of the taskbar as short as possible.
    /// </summary>
    private CardNumber[] CreateNumbers(HardwarePart part, CardInfo[] infos, CardSettings settings)
    {
        string color = settings.Style.GetNumberColor(part, settings.GetInfo(part).HasFlag(CardInfo.Label));

        CardNumber[] numbers = infos
            .Select(info => new CardNumber(GetShortText(part, info, settings), GetColor(part, info, settings, color), info == CardInfo.Temperature))
            .ToArray();

        // The widget shows the name, so a single speed needs no arrow.
        if (infos is [CardInfo.Download] && settings is WidgetSettings)
            numbers[0] = numbers[0] with { Text = GetText(part, CardInfo.Download, settings) };

        // Both speeds of the network share one unit if they can.
        if (infos.Length > 1 && infos[0] == CardInfo.Download && infos[1] == CardInfo.Upload)
        {
            (string value, string unit) = Split(numbers[0].Text);

            if (unit == Split(numbers[1].Text).Unit)
                numbers[0] = numbers[0] with { Text = value };
        }

        return numbers;
    }

    private PartCardContent WithLargeNumber(HardwarePart part, CardInfo main, CardSettings settings, PartCardContent content, string color)
    {
        if (main == CardInfo.None)
            return content;

        (string value, string unit) = Split(GetText(part, main, settings));

        return content with
        {
            Value = value,
            Unit = main == CardInfo.Frames ? " FPS" : unit,
            ValueColor = GetColor(part, main, settings, color),
            IsLong = main == CardInfo.Used && part != HardwarePart.Storage && GetFormat(part, settings) == AmountFormat.UsedAndTotal
        };
    }

    /// <summary>
    /// Chooses the reading for the large number.
    /// </summary>
    private static CardInfo GetMain(HardwarePart part, CardInfo[] infos) =>
        part == HardwarePart.VideoMemory && infos.Contains(CardInfo.Used) ? CardInfo.Used : infos.FirstOrDefault();

    /// <summary>
    /// Checks whether a large number is hard to understand without its name.
    /// </summary>
    private static bool NeedsName(HardwarePart part, CardInfo main) => main switch
    {
        CardInfo.Used => part == HardwarePart.Storage,
        CardInfo.None or CardInfo.Frames or CardInfo.Temperature or CardInfo.Share or CardInfo.Clock or CardInfo.Power or CardInfo.Fan or CardInfo.Download => false,
        _ => true
    };

    private string GetMainName(HardwarePart part, CardInfo main, CardSettings settings)
    {
        if (part == HardwarePart.Power && main == CardInfo.Power)
        {
            // The sum is incomplete while one part cannot be read.
            if (_hardware.Processor?.Power == null)
                return LanguageResources.OverlayGraphicsOnly;

            if (_hardware.Graphics?.Power == null)
                return LanguageResources.OverlayProcessorOnly;
        }

        return GetInfoName(part, main, settings);
    }

    private string GetRowName(HardwarePart part, CardInfo info, CardSettings settings)
    {
        bool hasDevices = settings.Labels == PartLabelStyle.Devices;

        return info switch
        {
            CardInfo.Average => LanguageResources.OverlayAverage,
            CardInfo.FrameTime => LanguageResources.OverlayFrameTime,
            CardInfo.Temperature => LanguageResources.OverlayTemperature,
            CardInfo.Share => LanguageResources.OverlayUsed,
            CardInfo.ProcessorPower when hasDevices && GetDeviceName(HardwarePart.Processor) is { } processor => processor.Split(' ')[^1],
            CardInfo.GraphicsPower when hasDevices && GetDeviceName(HardwarePart.Graphics) is { } graphics => graphics,
            _ => GetInfoName(part, info, settings)
        };
    }

    /// <summary>
    /// Writes one reading. Returns null if it could not be read.
    /// </summary>
    private string GetText(HardwarePart part, CardInfo info, CardSettings settings)
    {
        ProcessorReadings processor = part == HardwarePart.Processor ? _hardware.Processor : null;
        GraphicsReadings graphics = part is HardwarePart.Graphics or HardwarePart.VideoMemory ? _hardware.Graphics : null;
        DriveReadings drive = part == HardwarePart.Storage ? _hardware.Drive : null;
        (float? used, float? total) = GetMemory(part);
        AmountFormat format = GetFormat(part, settings);

        string text = info switch
        {
            CardInfo.Frames => FrameNumber(_game.FramesPerSecond),
            CardInfo.Average => FrameNumber(_history[HardwarePart.Frames].Average(sample => (double?)sample.Load)),
            CardInfo.Lowest => FrameNumber(_history[HardwarePart.Frames].Min(sample => (double?)sample.Load)),
            CardInfo.FrameTime => _game.FramesPerSecond is { } frames ? string.Format(CultureInfo.CurrentCulture, "{0:F1} ms", 1000 / frames) : NoFrames,
            CardInfo.Temperature => DashboardFormatter.Temperature(GetTemperature(part), TemperatureUnit),
            CardInfo.HotSpot => DashboardFormatter.Temperature(graphics?.HotSpot, TemperatureUnit),
            CardInfo.Load => DashboardFormatter.Percent(processor?.Load ?? graphics?.Load),
            CardInfo.Used when part == HardwarePart.Storage => DashboardFormatter.Percent(drive?.UsedShare),
            CardInfo.Used => GetAmount(format, used, total),
            CardInfo.Share => GetAmount(format == AmountFormat.Percent ? AmountFormat.Used : AmountFormat.Percent, used, total),
            CardInfo.Free => DashboardFormatter.Size(total - used),
            CardInfo.Clock => DashboardFormatter.Clock(part == HardwarePart.VideoMemory ? graphics?.MemoryClock : processor?.Clock ?? graphics?.Clock),
            CardInfo.Power when part == HardwarePart.Power => Watts(GetPower(_hardware)),
            CardInfo.Power => Watts(processor?.Power ?? graphics?.Power),
            CardInfo.Fan => DashboardFormatter.Number(processor?.Fan ?? graphics?.Fan, "{0:N0} RPM"),
            CardInfo.Busy => DashboardFormatter.Percent(drive?.Activity),
            CardInfo.Read => DashboardFormatter.Speed(drive?.ReadSpeed),
            CardInfo.Write => DashboardFormatter.Speed(drive?.WriteSpeed),
            CardInfo.Download => DashboardFormatter.Speed(_hardware.Network?.Download),
            CardInfo.Upload => DashboardFormatter.Speed(_hardware.Network?.Upload),
            CardInfo.ProcessorPower => Watts(_hardware.Processor?.Power),
            CardInfo.GraphicsPower => Watts(_hardware.Graphics?.Power),
            CardInfo.Peak when part == HardwarePart.Network => DashboardFormatter.Speed(GetPeak(part)),
            CardInfo.Peak => Watts(GetPeak(part)),
            _ => DashboardFormatter.Missing
        };

        return text == DashboardFormatter.Missing ? null : text;
    }

    /// <summary>
    /// Writes one reading for a place without names. Only readings that look like others get a hint.
    /// </summary>
    private string GetShortText(HardwarePart part, CardInfo info, CardSettings settings)
    {
        string text = GetText(part, info, settings);

        return info switch
        {
            // The degree sign is enough to recognize a temperature.
            CardInfo.Temperature or CardInfo.HotSpot when settings is TaskbarSettings => text.TrimEnd('C', 'F'),
            CardInfo.Free or CardInfo.Busy => AddWord(text, info, part, settings),
            CardInfo.Average or CardInfo.Lowest or CardInfo.Peak => $"{GetRowName(part, info, settings)} {text}",
            CardInfo.Read or CardInfo.Write => $"{GetInfoName(part, info, settings)[0]} {text}",
            CardInfo.Download => "↓ " + text,
            CardInfo.Upload => "↑ " + text,
            CardInfo.ProcessorPower => "CPU " + text,
            CardInfo.GraphicsPower => "GPU " + text,
            _ => text
        };
    }

    /// <summary>
    /// Writes one reading together with its meaning for the place beside a large number.
    /// </summary>
    private string GetNote(HardwarePart part, CardInfo info, CardSettings settings)
    {
        string text = GetText(part, info, settings);

        return info switch
        {
            CardInfo.Load => string.Format(CultureInfo.CurrentCulture, LanguageResources.OverlayLoadFormat, text),
            CardInfo.Used when part == HardwarePart.Storage => string.Format(CultureInfo.CurrentCulture, LanguageResources.OverlayFullFormat, text),
            CardInfo.Share => GetAmountNote(GetFormat(part, settings), GetMemory(part).Used, GetMemory(part).Total),
            CardInfo.HotSpot or CardInfo.Read or CardInfo.Write => $"{GetInfoName(part, info, settings)} {text}",
            CardInfo.Upload => string.Format(CultureInfo.CurrentCulture, LanguageResources.OverlayUploadFormat, text),
            _ => GetShortText(part, info, settings)
        };
    }

    private static string AddWord(string text, CardInfo info, HardwarePart part, CardSettings settings) =>
        $"{text} {GetInfoName(part, info, settings).ToLower(CultureInfo.CurrentCulture)}";

    private static string FrameNumber(double? value) => value == null ? NoFrames : string.Format(CultureInfo.CurrentCulture, "{0:F0}", value);

    private static AmountFormat GetFormat(HardwarePart part, CardSettings settings) =>
        (part == HardwarePart.VideoMemory ? settings?.VideoMemoryFormat : settings?.MemoryFormat) ?? AmountFormat.Percent;

    private (float? Used, float? Total) GetMemory(HardwarePart part) => part == HardwarePart.VideoMemory
        ? (_hardware.Graphics?.MemoryUsed, _hardware.Graphics?.MemoryTotal)
        : (_hardware.Memory?.Used, _hardware.Memory?.Total);

    private string GetColor(HardwarePart part, CardInfo info, CardSettings settings, string color)
    {
        float? temperature = info switch
        {
            CardInfo.Temperature => GetTemperature(part),
            CardInfo.HotSpot => _hardware.Graphics?.HotSpot,
            _ => null
        };

        if (temperature != null && settings.Style.Heat.IsOn)
            return settings.Style.Heat.GetColor(temperature.Value);

        return IsHot(part, info) ? settings.Style.GetHotColor() : color;
    }

    private float? GetTemperature(HardwarePart part) => part switch
    {
        HardwarePart.Processor => _hardware.Processor?.Temperature,
        HardwarePart.Graphics => _hardware.Graphics?.Temperature,
        HardwarePart.VideoMemory => _hardware.Graphics?.MemoryTemperature,
        HardwarePart.Storage => _hardware.Drive?.Temperature,
        _ => null
    };

    private bool IsHot(HardwarePart part, CardInfo info) => info switch
    {
        CardInfo.HotSpot => _hardware.Graphics?.HotSpot >= HotLimits.HotSpot,
        CardInfo.Temperature => GetTemperature(part) >= part switch
        {
            HardwarePart.Processor => HotLimits.Processor,
            HardwarePart.Graphics => HotLimits.Graphics,
            HardwarePart.VideoMemory => HotLimits.VideoMemory,
            _ => HotLimits.SolidStateDrive
        },
        _ => false
    };

    private double GetFill(HardwarePart part) => part switch
    {
        HardwarePart.Frames => Relative(part, (float?)_game.FramesPerSecond),
        HardwarePart.Processor => _hardware.Processor?.Load ?? 0,
        HardwarePart.Graphics => _hardware.Graphics?.Load ?? 0,
        HardwarePart.VideoMemory or HardwarePart.Memory => Share(GetMemory(part).Used, GetMemory(part).Total) ?? 0,
        HardwarePart.Storage => _hardware.Drive?.UsedShare ?? 0,
        HardwarePart.Network => Relative(part, _hardware.Network?.Download, NetworkFullScale),
        _ => Relative(part, GetPower(_hardware))
    };

    private GraphSample[] GetSamples(HardwarePart part, bool hasLine) => part switch
    {
        HardwarePart.Frames or HardwarePart.Power => GetRelativeSamples(part),
        HardwarePart.Network => GetRelativeSamples(part, NetworkFullScale),
        _ => _history[part].Select(sample => hasLine ? sample : sample with { Temperature = null }).ToArray()
    };

    /// <summary>
    /// Writes the part of the amount that the large number leaves out.
    /// </summary>
    private static string GetAmountNote(AmountFormat format, float? used, float? total) => format == AmountFormat.Percent
        ? string.Format(CultureInfo.CurrentCulture, LanguageResources.OverlayUsedOfFormat, Split(DashboardFormatter.Size(used)).Value, DashboardFormatter.Size(total))
        : string.Format(CultureInfo.CurrentCulture, LanguageResources.OverlayUsedFormat, DashboardFormatter.Percent(Share(used, total)));

    private static string Watts(float? value) => DashboardFormatter.Number(value, "{0:F0} W");

    private static float? GetPower(HardwareReadings hardware)
    {
        float? processor = hardware.Processor?.Power;
        float? graphics = hardware.Graphics?.Power;

        return processor == null && graphics == null ? null : (processor ?? 0) + (graphics ?? 0);
    }

    private static string GetAmount(AmountFormat format, float? used, float? total)
    {
        if (used == null || total == null)
            return DashboardFormatter.Missing;

        return format switch
        {
            AmountFormat.Percent => DashboardFormatter.Percent(Share(used, total)),
            AmountFormat.Used => DashboardFormatter.Size(used),
            _ => Split(DashboardFormatter.Size(used)).Value + "/" + DashboardFormatter.Size(total)
        };
    }

    private static float? Share(float? used, float? total) => total > 0 ? used * 100 / total : null;

    /// <summary>
    /// Separates a number from its unit. The unit keeps the space in front of it.
    /// </summary>
    private static (string Value, string Unit) Split(string text)
    {
        int end = text.Length;

        while (end > 0 && !char.IsAsciiDigit(text[end - 1]))
            end--;

        return end == 0 ? (text, string.Empty) : (text[..end], text[end..]);
    }

    private void Record(HardwarePart part, DateTime time, float? load, float? temperature)
    {
        List<GraphSample> samples = _history[part];

        samples.RemoveAll(sample => sample.Time < time - HeroCardViewModel.GraphSpan || sample.Time > time);
        samples.Add(new GraphSample(time, load, temperature));
    }

    private float? GetPeak(HardwarePart part) => _history[part].Max(sample => sample.Load);

    /// <summary>
    /// Compares a value without a natural limit with the highest one of the last minute.
    /// </summary>
    private double Relative(HardwarePart part, float? value, float minimumScale = 1) => value * 100 / Math.Max(minimumScale, GetPeak(part) ?? 0) ?? 0;

    private GraphSample[] GetRelativeSamples(HardwarePart part, float minimumScale = 1)
    {
        float scale = Math.Max(minimumScale, GetPeak(part) ?? 0);

        return _history[part].Select(sample => sample with { Load = sample.Load * 100 / scale }).ToArray();
    }
}
