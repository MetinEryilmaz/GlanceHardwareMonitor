// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Monitoring.Models;

/// <summary>
/// What a device is used for on this PC.
/// </summary>
public enum DeviceRole
{
    /// <summary>The drive that holds the operating system.</summary>
    SystemDrive,

    /// <summary>A drive with spinning disks.</summary>
    HardDrive,

    /// <summary>A drive without moving parts.</summary>
    SolidStateDrive,

    /// <summary>The network adapter that connects this PC to the internet.</summary>
    ActiveNetwork
}
