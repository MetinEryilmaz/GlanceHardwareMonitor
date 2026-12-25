// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// Counts the frames that a program shows. Windows keeps this count for every program that draws with the graphics card.
/// Nothing is loaded into the program, and no administrator rights are needed.
/// </summary>
internal sealed class WindowsFrameCounter : IDisposable
{
    private const uint QueryInformation = 0x0400;
    private const int ProcessNodeStatistics = 6;

    /// <summary>
    /// The most graphics engines that a graphics card is expected to have.
    /// </summary>
    private const int MaximumNodes = 32;

    private readonly IntPtr _process;
    private readonly List<Engine> _engines = new();

    private long _lastReading;

    /// <summary>
    /// Starts counting.
    /// </summary>
    /// <param name="processId">The process identifier of the program.</param>
    public WindowsFrameCounter(int processId)
    {
        // The layout of the statistics is only known for 64-bit programs.
        if (!Environment.Is64BitProcess)
            return;

        // Some games refuse this, for example while a cheat protection runs.
        _process = OpenProcess(QueryInformation, false, processId);

        if (_process == IntPtr.Zero)
            return;

        foreach (AdapterInfo adapter in GetAdapters())
        {
            for (uint node = 0; node < MaximumNodes; node++)
            {
                if (GetFrameCount(adapter, node) is { } count)
                    _engines.Add(new Engine(adapter, node) { Count = count });
            }
        }

        _lastReading = Stopwatch.GetTimestamp();
    }

    /// <summary>
    /// Gets the frames per second since the previous call.
    /// </summary>
    /// <returns>The frames per second. A null value indicates that they could not be read.</returns>
    public double? Read()
    {
        if (_engines.Count == 0)
            return null;

        uint frames = 0;

        foreach (Engine engine in _engines)
        {
            if (GetFrameCount(engine.Adapter, engine.Node) is not { } count)
                continue;

            // A frame passes through one engine. The others belong to video, copies and similar work.
            frames = Math.Max(frames, unchecked(count - engine.Count));
            engine.Count = count;
        }

        long now = Stopwatch.GetTimestamp();
        double seconds = Stopwatch.GetElapsedTime(_lastReading, now).TotalSeconds;
        _lastReading = now;

        return frames == 0 || seconds <= 0 ? null : frames / seconds;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_process != IntPtr.Zero)
            CloseHandle(_process);
    }

    private uint? GetFrameCount(AdapterInfo adapter, uint node)
    {
        QueryStatistics query = new()
        {
            Type = ProcessNodeStatistics,
            AdapterLow = adapter.Low,
            AdapterHigh = adapter.High,
            Process = _process,
            Node = node
        };

        return D3DKMTQueryStatistics(ref query) == 0 ? query.PresentedFrames : null;
    }

    private static AdapterInfo[] GetAdapters()
    {
        AdapterList list = new();

        if (D3DKMTEnumAdapters2(ref list) != 0 || list.Count == 0)
            return [];

        AdapterInfo[] adapters = new AdapterInfo[list.Count];
        GCHandle pinned = GCHandle.Alloc(adapters, GCHandleType.Pinned);

        try
        {
            list.Adapters = pinned.AddrOfPinnedObject();

            if (D3DKMTEnumAdapters2(ref list) != 0)
                return [];
        }
        finally
        {
            pinned.Free();
        }

        // Only the numbers of the adapters are needed. Windows opened each one as well.
        foreach (AdapterInfo adapter in adapters)
        {
            uint handle = adapter.Handle;
            D3DKMTCloseAdapter(ref handle);
        }

        return adapters[..(int)list.Count];
    }

    /// <summary>
    /// A graphics engine with the last frame count.
    /// </summary>
    private sealed class Engine(AdapterInfo adapter, uint node)
    {
        public AdapterInfo Adapter { get; } = adapter;

        public uint Node { get; } = node;

        public uint Count { get; set; }
    }

    /// <summary>
    /// The parts of D3DKMT_QUERYSTATISTICS that are needed here. The real structure has 808 bytes.
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = 1024)]
    private struct QueryStatistics
    {
        [FieldOffset(0)]
        public int Type;

        [FieldOffset(4)]
        public uint AdapterLow;

        [FieldOffset(8)]
        public int AdapterHigh;

        [FieldOffset(16)]
        public IntPtr Process;

        /// <summary>
        /// The software packets of a program on one engine. Windows sends exactly one with each presented frame.
        /// </summary>
        [FieldOffset(156)]
        public uint PresentedFrames;

        [FieldOffset(800)]
        public uint Node;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterList
    {
        public uint Count;
        public IntPtr Adapters;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterInfo
    {
        public uint Handle;
        public uint Low;
        public int High;
        public uint SourceCount;
        public int MovesPresent;
    }

    [DllImport("gdi32.dll")]
    private static extern int D3DKMTQueryStatistics(ref QueryStatistics query);

    [DllImport("gdi32.dll")]
    private static extern int D3DKMTEnumAdapters2(ref AdapterList list);

    [DllImport("gdi32.dll")]
    private static extern int D3DKMTCloseAdapter(ref uint handle);

    [DllImport("kernel32.dll")]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
