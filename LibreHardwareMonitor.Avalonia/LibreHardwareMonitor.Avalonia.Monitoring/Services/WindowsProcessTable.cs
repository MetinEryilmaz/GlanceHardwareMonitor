// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// One entry of the Windows process table.
/// </summary>
/// <param name="Id">The process identifier.</param>
/// <param name="ParentId">The identifier of the process that started it. That process may have ended.</param>
/// <param name="Created">The creation time in 100 ns units.</param>
/// <param name="ProcessorTime">The processor time used so far in 100 ns units.</param>
/// <param name="PrivateWorkingSet">The bytes in RAM that belong to this process alone.</param>
/// <param name="Committed">The bytes promised to this process.</param>
/// <param name="Name">The file name of the program.</param>
internal readonly record struct ProcessSample(int Id, int ParentId, long Created, long ProcessorTime, long PrivateWorkingSet, long Committed, string Name);

/// <summary>
/// Reads all processes with a single system call. Does not open the processes and needs no administrator rights.
/// </summary>
internal sealed class WindowsProcessTable : IDisposable
{
    private const int SystemProcessInformation = 5;
    private const int SystemProcessIdInformation = 88;
    private const int ProcessCommandLineInformation = 60;
    private const int InfoLengthMismatch = unchecked((int)0xC0000004);
    private const uint QueryLimitedInformation = 0x1000;

    /// <summary>
    /// The largest path that Windows returns, in bytes.
    /// </summary>
    private const ushort MaximumPathBytes = 65534;

    /// <summary>
    /// The names of programs seen so far. Avoids a new string per process and reading.
    /// </summary>
    private readonly Dictionary<(int Id, long Created), string> _names = new();

    private readonly List<ProcessSample> _samples = new();

    private IntPtr _buffer;
    private int _bufferSize = 1024 * 1024;

    /// <summary>
    /// Reads the current process table.
    /// </summary>
    /// <returns>The processes. The list is reused by the next call.</returns>
    public IReadOnlyList<ProcessSample> Read()
    {
        _samples.Clear();

        if (_buffer == IntPtr.Zero)
            _buffer = Marshal.AllocHGlobal(_bufferSize);

        int status;

        // Grow the buffer until the table fits. New processes can appear between two calls.
        while ((status = NtQuerySystemInformation(SystemProcessInformation, _buffer, _bufferSize, out int needed)) == InfoLengthMismatch)
        {
            _bufferSize = Math.Max(_bufferSize * 2, needed + 64 * 1024);
            Marshal.FreeHGlobal(_buffer);
            _buffer = IntPtr.Zero;
            _buffer = Marshal.AllocHGlobal(_bufferSize);
        }

        if (status != 0)
            return _samples;

        IntPtr entry = _buffer;

        while (true)
        {
            ProcessInformation info = Marshal.PtrToStructure<ProcessInformation>(entry);
            int id = (int)info.UniqueProcessId;

            // Process 0 is the idle time and not a program.
            if (id != 0)
            {
                (int, long) key = (id, info.CreateTime);

                if (!_names.TryGetValue(key, out string name))
                {
                    name = info.ImageName.Buffer == IntPtr.Zero
                        ? "System"
                        : Marshal.PtrToStringUni(info.ImageName.Buffer, info.ImageName.Length / 2);

                    _names[key] = name;
                }

                _samples.Add(new ProcessSample(id,
                    (int)info.InheritedFromUniqueProcessId,
                    info.CreateTime,
                    info.UserTime + info.KernelTime,
                    info.WorkingSetPrivateSize,
                    (long)info.PrivatePageCount,
                    name));
            }

            if (info.NextEntryOffset == 0)
                break;

            entry += (int)info.NextEntryOffset;
        }

        // Forget the names of ended processes once they outnumber the running ones.
        if (_names.Count > _samples.Count * 2)
        {
            HashSet<(int, long)> running = _samples.Select(sample => (sample.Id, sample.Created)).ToHashSet();

            foreach ((int, long) key in _names.Keys.Where(key => !running.Contains(key)).ToList())
                _names.Remove(key);
        }

        return _samples;
    }

    /// <summary>
    /// Gets the program file of a process without opening the process.
    /// </summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>The path. A null value indicates that the process has no file or has ended.</returns>
    public static string GetPath(int processId)
    {
        IntPtr text = Marshal.AllocHGlobal(MaximumPathBytes);

        try
        {
            ProcessIdInformation info = new()
            {
                ProcessId = processId,
                ImageName = new UnicodeString { MaximumLength = MaximumPathBytes, Buffer = text }
            };

            if (NtQuerySystemInformation(SystemProcessIdInformation, ref info, Marshal.SizeOf<ProcessIdInformation>(), out _) != 0 ||
                info.ImageName.Length == 0)
            {
                return null;
            }

            return ToDrivePath(Marshal.PtrToStringUni(text, info.ImageName.Length / 2));
        }
        finally
        {
            Marshal.FreeHGlobal(text);
        }
    }

    /// <summary>
    /// Gets the command line of a process. Opens the process with the least rights that allow it.
    /// </summary>
    /// <param name="processId">The process identifier.</param>
    /// <returns>The command line. An empty value indicates that it could not be read.</returns>
    public static string GetCommandLine(int processId)
    {
        IntPtr process = OpenProcess(QueryLimitedInformation, false, processId);

        if (process == IntPtr.Zero)
            return string.Empty;

        IntPtr buffer = IntPtr.Zero;

        try
        {
            NtQueryInformationProcess(process, ProcessCommandLineInformation, IntPtr.Zero, 0, out int length);

            if (length <= 0)
                return string.Empty;

            buffer = Marshal.AllocHGlobal(length);

            if (NtQueryInformationProcess(process, ProcessCommandLineInformation, buffer, length, out _) != 0)
                return string.Empty;

            UnicodeString text = Marshal.PtrToStructure<UnicodeString>(buffer);

            return text.Buffer == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUni(text.Buffer, text.Length / 2);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
            CloseHandle(process);
        }
    }

    /// <summary>
    /// Reads the installed and the free memory.
    /// </summary>
    /// <returns>The total and the available bytes.</returns>
    public static (long Total, long Available) GetMemory()
    {
        MemoryStatus status = new() { Length = (uint)Marshal.SizeOf<MemoryStatus>() };

        return GlobalMemoryStatusEx(ref status) ? ((long)status.TotalPhysical, (long)status.AvailablePhysical) : (0, 0);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Marshal.FreeHGlobal(_buffer);
        _buffer = IntPtr.Zero;
    }

    /// <summary>
    /// Replaces the device name at the start of a kernel path with its drive letter.
    /// </summary>
    /// <param name="devicePath">The path, for example \Device\HarddiskVolume3\Windows\explorer.exe.</param>
    /// <returns>The path with a drive letter, or the unchanged path if no drive matches.</returns>
    private static string ToDrivePath(string devicePath)
    {
        char[] target = new char[1024];

        foreach (string drive in Environment.GetLogicalDrives())
        {
            string letter = drive.TrimEnd('\\');

            if (QueryDosDevice(letter, target, target.Length) == 0)
                continue;

            string device = new string(target, 0, Array.IndexOf(target, '\0')) + "\\";

            if (devicePath.StartsWith(device, StringComparison.OrdinalIgnoreCase))
                return letter + "\\" + devicePath[device.Length..];
        }

        return devicePath;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct UnicodeString
    {
        public ushort Length;
        public ushort MaximumLength;
        public IntPtr Buffer;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessIdInformation
    {
        public IntPtr ProcessId;
        public UnicodeString ImageName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public uint NextEntryOffset;
        public uint NumberOfThreads;
        public long WorkingSetPrivateSize;
        public uint HardFaultCount;
        public uint NumberOfThreadsHighWatermark;
        public ulong CycleTime;
        public long CreateTime;
        public long UserTime;
        public long KernelTime;
        public UnicodeString ImageName;
        public int BasePriority;
        public IntPtr UniqueProcessId;
        public IntPtr InheritedFromUniqueProcessId;
        public uint HandleCount;
        public uint SessionId;
        public UIntPtr UniqueProcessKey;
        public UIntPtr PeakVirtualSize;
        public UIntPtr VirtualSize;
        public uint PageFaultCount;
        public UIntPtr PeakWorkingSetSize;
        public UIntPtr WorkingSetSize;
        public UIntPtr QuotaPeakPagedPoolUsage;
        public UIntPtr QuotaPagedPoolUsage;
        public UIntPtr QuotaPeakNonPagedPoolUsage;
        public UIntPtr QuotaNonPagedPoolUsage;
        public UIntPtr PagefileUsage;
        public UIntPtr PeakPagefileUsage;
        public UIntPtr PrivatePageCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQuerySystemInformation(int informationClass, IntPtr information, int length, out int returnLength);

    [DllImport("ntdll.dll")]
    private static extern int NtQuerySystemInformation(int informationClass, ref ProcessIdInformation information, int length, out int returnLength);

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(IntPtr process, int informationClass, IntPtr information, int length, out int returnLength);

    [DllImport("kernel32.dll")]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "QueryDosDeviceW")]
    private static extern uint QueryDosDevice(string deviceName, [Out] char[] targetPath, int maximumLength);
}
