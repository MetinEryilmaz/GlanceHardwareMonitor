// SPDX-License-Identifier: MPL-2.0

using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LibreHardwareMonitor.Hardware;
using Microsoft.Win32.SafeHandles;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// Finds the system drive, the kind of each other drive and the network adapter in use.
/// </summary>
internal sealed class DeviceRoleResolver
{
    private const uint GetDeviceNumber = 0x002D1080;
    private const uint QueryProperty = 0x002D1400;
    private const int SeekPenaltyProperty = 7;

    /// <summary>
    /// The time after which the active network adapter is looked up again.
    /// </summary>
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(30);

    private IReadOnlyDictionary<string, DeviceRole> _roles = new Dictionary<string, DeviceRole>();
    private int _deviceCount = -1;
    private long _nextRefresh;

    /// <summary>
    /// Gets the roles of the devices. Looks them up again when devices change and from time to time.
    /// </summary>
    /// <param name="hardware">The devices that are monitored.</param>
    /// <returns>The roles by hardware identifier. Devices without a role are missing.</returns>
    public IReadOnlyDictionary<string, DeviceRole> Resolve(IList<IHardware> hardware)
    {
        long now = Environment.TickCount64;

        if (hardware.Count == _deviceCount && now < _nextRefresh)
            return _roles;

        Dictionary<string, DeviceRole> roles = new();
        int? systemDrive = OperatingSystem.IsWindows() ? GetSystemDriveNumber() : null;
        string activeNetwork = GetActiveNetworkId();

        foreach (IHardware device in hardware)
        {
            string identifier = device.Identifier.ToString();

            if (device.HardwareType == HardwareType.Storage)
            {
                // The identifier ends with the number that Windows gave the drive, for example /nvme/1.
                if (int.TryParse(identifier.AsSpan(identifier.LastIndexOf('/') + 1), out int number) && systemDrive != null)
                    roles[identifier] = number == systemDrive ? DeviceRole.SystemDrive : HasSpinningDisks(number) ? DeviceRole.HardDrive : DeviceRole.SolidStateDrive;
            }
            else if (device.HardwareType == HardwareType.Network &&
                     activeNetwork != null &&
                     Uri.UnescapeDataString(identifier).EndsWith(activeNetwork, StringComparison.OrdinalIgnoreCase))
            {
                roles[identifier] = DeviceRole.ActiveNetwork;
            }
        }

        _roles = roles;
        _deviceCount = hardware.Count;
        _nextRefresh = now + (long)RefreshInterval.TotalMilliseconds;

        return _roles;
    }

    /// <summary>
    /// Finds the adapter that has a route to the internet.
    /// </summary>
    /// <returns>The adapter identifier. A null value indicates that no adapter is connected.</returns>
    private static string GetActiveNetworkId()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up &&
                                  adapter.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) &&
                                  adapter.GetIPProperties().GatewayAddresses.Any(gateway => !gateway.Address.Equals(IPAddress.Any)))
                .OrderByDescending(adapter => adapter.GetIPStatistics().BytesReceived)
                .FirstOrDefault()?.Id;
        }
        catch (NetworkInformationException)
        {
            return null;
        }
    }

    private static int? GetSystemDriveNumber()
    {
        string letter = Path.GetPathRoot(Environment.SystemDirectory).TrimEnd('\\');
        using SafeFileHandle volume = Open(letter);

        return !volume.IsInvalid &&
               DeviceIoControl(volume, GetDeviceNumber, IntPtr.Zero, 0, out DeviceNumber number, Marshal.SizeOf<DeviceNumber>(), out _, IntPtr.Zero)
            ? number.Number
            : null;
    }

    private static bool HasSpinningDisks(int driveNumber)
    {
        using SafeFileHandle drive = Open("PhysicalDrive" + driveNumber);
        PropertyQuery query = new() { PropertyId = SeekPenaltyProperty };

        return !drive.IsInvalid &&
               DeviceIoControl(drive, QueryProperty, ref query, Marshal.SizeOf<PropertyQuery>(), out SeekPenalty penalty, Marshal.SizeOf<SeekPenalty>(), out _, IntPtr.Zero) &&
               penalty.IncursSeekPenalty != 0;
    }

    /// <summary>
    /// Opens a drive for questions about it. Asks for no access to its contents, which needs no administrator rights.
    /// </summary>
    private static SafeFileHandle Open(string name) => CreateFile(@"\\.\" + name, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);

    [StructLayout(LayoutKind.Sequential)]
    private struct DeviceNumber
    {
        public int DeviceType;
        public int Number;
        public int PartitionNumber;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyQuery
    {
        public int PropertyId;
        public int QueryType;
        public int AdditionalParameters;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SeekPenalty
    {
        public uint Version;
        public uint Size;
        public byte IncursSeekPenalty;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateFileW")]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);

    [DllImport("kernel32.dll")]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code, IntPtr input, int inputSize, out DeviceNumber output, int outputSize, out int returned, IntPtr overlapped);

    [DllImport("kernel32.dll")]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code, ref PropertyQuery input, int inputSize, out SeekPenalty output, int outputSize, out int returned, IntPtr overlapped);
}
