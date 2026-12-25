// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Monitoring.Models;

/// <summary>
/// What a release of memory achieved.
/// </summary>
/// <param name="Released">The bytes in RAM that the processes gave back and did not load again at once.</param>
/// <param name="Processes">The number of processes that gave memory back.</param>
/// <param name="Denied">The number of processes that Windows does not let this app change.</param>
public sealed record MemoryReleaseResult(long Released, int Processes, int Denied);
