// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Monitoring.Models;

/// <summary>
/// What the running apps use at one moment.
/// </summary>
/// <param name="Updated">The time of the reading.</param>
/// <param name="TotalMemory">The installed memory available to the system in bytes.</param>
/// <param name="UsedMemory">The memory in use in bytes.</param>
/// <param name="ProcessorClock">The current processor clock in megahertz. A null value indicates that it could not be read.</param>
/// <param name="Groups">The app groups, largest first.</param>
public sealed record AppUsageSnapshot(DateTime Updated,
    long TotalMemory,
    long UsedMemory,
    double? ProcessorClock,
    IReadOnlyList<AppUsageGroup> Groups);

/// <summary>
/// A set of apps that belong together, such as Unity with its editors and helpers.
/// </summary>
/// <param name="Key">The identifier that stays the same between readings.</param>
/// <param name="Name">The display name.</param>
/// <param name="Kind">The kind of group.</param>
/// <param name="Usage">The sum over all apps of the group.</param>
/// <param name="Apps">The apps of the group, largest first.</param>
public sealed record AppUsageGroup(string Key, string Name, AppGroupKind Kind, AppUsageValues Usage, IReadOnlyList<AppUsageEntry> Apps);

/// <summary>
/// One app within a group. Several processes of the same program count as one app.
/// </summary>
/// <param name="Key">The identifier that stays the same between readings.</param>
/// <param name="Name">The display name.</param>
/// <param name="StartedBy">The name of the other group that started this app. A null value indicates that there is none.</param>
/// <param name="Usage">The sum over all processes of the app.</param>
/// <param name="Processes">The processes of the app, largest first.</param>
public sealed record AppUsageEntry(string Key, string Name, string StartedBy, AppUsageValues Usage, IReadOnlyList<AppUsageProcess> Processes);

/// <summary>
/// One running process.
/// </summary>
/// <param name="Id">The process identifier.</param>
/// <param name="Created">The creation time in 100 ns units.</param>
/// <param name="Name">The file name of the program.</param>
/// <param name="CanRelease">Whether its memory can be released. Windows itself, games, anti-cheat and antivirus programs are left alone.</param>
/// <param name="Usage">What the process uses.</param>
public sealed record AppUsageProcess(int Id, long Created, string Name, bool CanRelease, AppUsageValues Usage);

/// <summary>
/// The measurements shown for a process, an app or a group.
/// </summary>
/// <param name="InMemory">The bytes in RAM that belong to this process alone.</param>
/// <param name="Unused">The bytes in RAM that the app holds without using them. A null value indicates that this is unknown.</param>
/// <param name="Reserved">The bytes that are promised to the app but are not in RAM.</param>
/// <param name="Processor">The share of the whole processor in percent.</param>
/// <param name="Graphics">The share of the busiest graphics engine in percent. A null value indicates that it could not be read.</param>
public readonly record struct AppUsageValues(long InMemory, long? Unused, long Reserved, double Processor, double? Graphics);

/// <summary>
/// The kinds of app groups.
/// </summary>
public enum AppGroupKind
{
    /// <summary>An installed app or a publisher.</summary>
    App,

    /// <summary>Windows itself and its services.</summary>
    Windows,

    /// <summary>Memory in use that belongs to no single app.</summary>
    Shared
}
