// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// Reads the graphics load of each process and the processor clock from the Windows performance counters.
/// These need neither administrator rights nor a sensor driver.
/// </summary>
internal sealed class WindowsPerformanceCounters : IDisposable
{
    private const uint FormatDouble = 0x00000200;
    private const uint FormatNoCap = 0x00008000;
    private const uint MoreData = 0x800007D2;

    private readonly IntPtr _query;
    private readonly IntPtr _graphicsCounter;
    private readonly IntPtr _performanceCounter;
    private readonly IntPtr _frequencyCounter;

    private IntPtr _buffer;
    private uint _bufferSize;

    /// <summary>
    /// Opens the counters. A counter that does not exist on this PC is skipped.
    /// </summary>
    public WindowsPerformanceCounters()
    {
        if (PdhOpenQuery(null, IntPtr.Zero, out _query) != 0)
            return;

        _graphicsCounter = Add(@"\GPU Engine(*)\Utilization Percentage");
        _performanceCounter = Add(@"\Processor Information(_Total)\% Processor Performance");
        _frequencyCounter = Add(@"\Processor Information(_Total)\Processor Frequency");

        // Load counters compare two readings, so the first one only sets the starting point.
        PdhCollectQueryData(_query);
    }

    /// <summary>
    /// Takes a new reading.
    /// </summary>
    /// <param name="graphicsLoad">Receives the load in percent for each process and graphics engine.</param>
    /// <param name="processorClock">Receives the processor clock in megahertz, or null if it could not be read.</param>
    /// <returns>Whether the graphics load could be read.</returns>
    public bool Read(Dictionary<(int ProcessId, string Engine), double> graphicsLoad, out double? processorClock)
    {
        graphicsLoad.Clear();
        processorClock = null;

        if (_query == IntPtr.Zero || PdhCollectQueryData(_query) != 0)
            return false;

        // The performance value rises above 100 % while the processor boosts.
        if (GetValue(_performanceCounter) is { } performance && GetValue(_frequencyCounter) is { } frequency && frequency > 0)
            processorClock = frequency * performance / 100;

        return ReadGraphicsLoad(graphicsLoad);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_query != IntPtr.Zero)
            PdhCloseQuery(_query);

        Marshal.FreeHGlobal(_buffer);
        _buffer = IntPtr.Zero;
    }

    private IntPtr Add(string path) => PdhAddEnglishCounter(_query, path, IntPtr.Zero, out IntPtr counter) == 0 ? counter : IntPtr.Zero;

    private static double? GetValue(IntPtr counter)
    {
        if (counter == IntPtr.Zero ||
            PdhGetFormattedCounterValue(counter, FormatDouble | FormatNoCap, IntPtr.Zero, out CounterValue value) != 0 ||
            value.Status > 1)
        {
            return null;
        }

        return value.Value;
    }

    private bool ReadGraphicsLoad(Dictionary<(int ProcessId, string Engine), double> graphicsLoad)
    {
        if (_graphicsCounter == IntPtr.Zero)
            return false;

        uint size = _bufferSize;
        uint status;
        uint count;

        while ((status = PdhGetFormattedCounterArray(_graphicsCounter, FormatDouble, ref size, out count, _buffer)) == MoreData)
        {
            // Leave room for processes that start before the next reading.
            _bufferSize = size + size / 4;
            size = _bufferSize;
            Marshal.FreeHGlobal(_buffer);
            _buffer = IntPtr.Zero;
            _buffer = Marshal.AllocHGlobal((int)_bufferSize);
        }

        if (status != 0)
            return false;

        int itemSize = Marshal.SizeOf<CounterItem>();

        for (int index = 0; index < count; index++)
        {
            CounterItem item = Marshal.PtrToStructure<CounterItem>(_buffer + index * itemSize);

            if (item.Value.Status > 1 || item.Value.Value < 0.05)
                continue;

            // The name looks like pid_1234_luid_0x0_0xF0B4_phys_0_eng_0_engtype_3D.
            string name = Marshal.PtrToStringUni(item.Name);
            int separator = name.IndexOf('_', 4);

            if (separator < 0 || !name.StartsWith("pid_", StringComparison.Ordinal) || !int.TryParse(name.AsSpan(4, separator - 4), out int processId))
                continue;

            (int, string) key = (processId, name[separator..]);
            graphicsLoad[key] = graphicsLoad.GetValueOrDefault(key) + item.Value.Value;
        }

        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CounterValue
    {
        public uint Status;
        public double Value;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CounterItem
    {
        public IntPtr Name;
        public CounterValue Value;
    }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhOpenQueryW")]
    private static extern uint PdhOpenQuery(string dataSource, IntPtr userData, out IntPtr query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhAddEnglishCounterW")]
    private static extern uint PdhAddEnglishCounter(IntPtr query, string path, IntPtr userData, out IntPtr counter);

    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(IntPtr query);

    [DllImport("pdh.dll")]
    private static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, IntPtr type, out CounterValue value);

    [DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW")]
    private static extern uint PdhGetFormattedCounterArray(IntPtr counter, uint format, ref uint bufferSize, out uint itemCount, IntPtr buffer);

    [DllImport("pdh.dll")]
    private static extern uint PdhCloseQuery(IntPtr query);
}
