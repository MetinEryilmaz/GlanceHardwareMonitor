// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Monitoring.Models;

/// <summary>
/// Captures the hardware sensor tree at a particular time.
/// </summary>
public sealed class SensorTreeSnapshot
{
    /// <summary>
    /// Initializes a sensor tree snapshot.
    /// </summary>
    /// <param name="updated">The time when the snapshot was captured.</param>
    /// <param name="roots">The top-level tree nodes.</param>
    /// <param name="roles">The use of single devices by identifier. A null value indicates that nothing is known.</param>
    /// <param name="memoryName">The kind of the memory modules, such as DDR4-3200. A null value indicates that it is unknown.</param>
    public SensorTreeSnapshot(DateTime updated,
        IReadOnlyList<SensorTreeNodeSnapshot> roots,
        IReadOnlyDictionary<string, DeviceRole> roles = null,
        string memoryName = null)
    {
        Updated = updated;
        Roots = roots;
        Roles = roles ?? new Dictionary<string, DeviceRole>();
        MemoryName = memoryName;
    }

    /// <summary>
    /// Gets the time when this snapshot was captured.
    /// </summary>
    public DateTime Updated { get; }

    /// <summary>
    /// Gets the top-level tree nodes.
    /// </summary>
    public IReadOnlyList<SensorTreeNodeSnapshot> Roots { get; }

    /// <summary>
    /// Gets what single devices are used for, by hardware identifier. Devices without a known use are missing.
    /// </summary>
    public IReadOnlyDictionary<string, DeviceRole> Roles { get; }

    /// <summary>
    /// Gets the kind of the memory modules, such as DDR4-3200. A null value indicates that it is unknown.
    /// </summary>
    public string MemoryName { get; }
}
