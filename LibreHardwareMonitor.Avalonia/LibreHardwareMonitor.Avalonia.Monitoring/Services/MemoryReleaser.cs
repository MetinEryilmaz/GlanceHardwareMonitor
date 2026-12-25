// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// Takes RAM back from apps. Windows loads the parts that an app still needs again when the app uses them.
/// It can keep the rest in compressed form, so the free memory of the PC can grow by less than an app gives back.
/// </summary>
public static class MemoryReleaser
{
    private const uint QueryLimitedInformation = 0x1000;
    private const uint SetQuota = 0x0100;

    /// <summary>
    /// The time in which apps load back what they need, so that the result does not promise too much.
    /// </summary>
    private static readonly TimeSpan SettlingTime = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Takes back the RAM of processes. Leaves out games, their guards and processes that have ended.
    /// </summary>
    /// <param name="processes">The processes.</param>
    /// <returns>The result after a few seconds.</returns>
    public static Task<MemoryReleaseResult> ReleaseAsync(IReadOnlyCollection<AppUsageProcess> processes)
    {
        return Task.Run(() => OperatingSystem.IsWindows() ? ReleaseOnWindowsAsync(processes) : Task.FromResult(new MemoryReleaseResult(0, 0, 0)));
    }

    [SupportedOSPlatform("windows")]
    private static async Task<MemoryReleaseResult> ReleaseOnWindowsAsync(IReadOnlyCollection<AppUsageProcess> processes)
    {
        using WindowsProcessTable table = new();

        Dictionary<(int Id, long Created), long> before = ReadMemory(table);
        List<(int Id, long Created)> released = [];
        int denied = 0;

        foreach (AppUsageProcess process in processes.Where(process => process.CanRelease && before.ContainsKey((process.Id, process.Created))))
        {
            // Windows may have learned since the last reading that a program is a game.
            if (GameDetector.IsProtected(WindowsProcessTable.GetPath(process.Id)))
                continue;

            if (Release(process))
                released.Add((process.Id, process.Created));
            else
                denied++;
        }

        if (released.Count == 0)
            return new MemoryReleaseResult(0, 0, denied);

        await Task.Delay(SettlingTime).ConfigureAwait(false);

        Dictionary<(int Id, long Created), long> after = ReadMemory(table);

        // A process that ended in the meantime did not give its memory back because of this.
        long difference = released.Where(after.ContainsKey).Sum(process => before[process] - after[process]);

        return new MemoryReleaseResult(Math.Max(0, difference), released.Count, denied);
    }

    private static Dictionary<(int Id, long Created), long> ReadMemory(WindowsProcessTable table) =>
        table.Read().ToDictionary(process => (process.Id, process.Created), process => process.PrivateWorkingSet);

    [SupportedOSPlatform("windows")]
    private static bool Release(AppUsageProcess process)
    {
        IntPtr handle = OpenProcess(QueryLimitedInformation | SetQuota, false, process.Id);

        if (handle == IntPtr.Zero)
            return false;

        try
        {
            // Windows can give the number of an ended process to a new one.
            return GetProcessTimes(handle, out long created, out _, out _, out _) && created == process.Created && EmptyWorkingSet(handle);
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll")]
    private static extern bool GetProcessTimes(IntPtr process, out long created, out long ended, out long kernelTime, out long userTime);

    [DllImport("kernel32.dll", EntryPoint = "K32EmptyWorkingSet")]
    private static extern bool EmptyWorkingSet(IntPtr process);
}
