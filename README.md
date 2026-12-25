# Glance Hardware Monitor
[![GitHub license](https://img.shields.io/github/license/LibreHardwareMonitor/LibreHardwareMonitor?label=License)](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/master/LICENSE)

[![NuGet](https://img.shields.io/nuget/v/LibreHardwareMonitorLib?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/LibreHardwareMonitorLib/)
[![NuGet (Prerelases)](https://img.shields.io/nuget/vpre/LibreHardwareMonitorLib?label=NuGet-Prerelease&logo=nuget&logoColor=white)](https://www.nuget.org/packages/LibreHardwareMonitorLib/)
[![Downloads](https://img.shields.io/nuget/dt/LibreHardwareMonitorLib?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/LibreHardwareMonitorLib/)

Libre Hardware Monitor is free software that can monitor the temperature sensors, fan speeds, voltages, load and clock speeds of your computer. 

> [!NOTE]
> Glance Hardware Monitor is a fork of [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) with a new interface for the Avalonia application:
> a dashboard, memory use by app, themes, an overlay, desktop widgets and a small display on the Windows taskbar.
> It is not made or supported by the LibreHardwareMonitor team.

## What's included?
| Name| Build Status |
| --- | --- |
| **LibreHardwareMonitorLib** <br /> Library that allows you to use all features in your own application | [![Build status](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions/workflows/master.yml/badge.svg)](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions) |
| **LibreHardwareMonitor.Windows.Forms** <br /> Windows Forms based application that presents all data in a graphical interface | [![Build status](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions/workflows/master.yml/badge.svg)](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions) |
| **LibreHardwareMonitor.Avalonia** <br /> Avalonia based application that presents all data in a graphical interface <br/> _In development, not recommended yet_ | [![Build status](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions/workflows/master.yml/badge.svg)](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions) |

## What can it do?
You can read information from devices such as:
- Motherboards
- Intel and AMD processors
- NVIDIA, AMD and Intel graphics cards
- HDD, SSD and NVMe hard drives
- Network cards

## Where can I download it?
**Glance Hardware Monitor:** download `GlanceHardwareMonitor.exe` for 64-bit Windows [here](https://github.com/MetinEryilmaz/GlanceHardwareMonitor/releases).
It is a test version. There is no installer: put the exe anywhere you like and start it.

**The original:** download the latest release of LibreHardwareMonitor [here](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases).

### Where are my settings?
Glance Hardware Monitor saves its settings in this file:
```
%USERPROFILE%\AppData\LocalLow\GlanceHardwareMonitor\settings.json
```
To open the folder, press <kbd>Win</kbd> + <kbd>R</kbd>, paste `%USERPROFILE%\AppData\LocalLow\GlanceHardwareMonitor` and press <kbd>Enter</kbd>.

- **Moving the app:** you can put the exe anywhere, your settings stay. If "Start at sign-in" is on, turn it off and on again after moving it, because Windows remembers the old place.
- **Updating from test version 1, 2 or 3:** these versions saved `settings.json` next to the exe. Put the new exe in the same folder. On its first start it moves the file to the new place.
- **If both files exist,** the one in `LocalLow` is used and the other one is left alone.
- **Resetting everything:** exit the app from its system tray icon and delete the file.

### Nightly builds of the original
If you have a **GitHub** account, you can download nightly builds [here](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/actions).

Otherwise, you can download the *latest* nightly build
[here (Windows.Forms)](https://nightly.link/LibreHardwareMonitor/LibreHardwareMonitor/workflows/master/master/LibreHardwareMonitor.Windows.Forms.zip)
or [here (Avalonia)](https://nightly.link/LibreHardwareMonitor/LibreHardwareMonitor/workflows/master/master/LibreHardwareMonitor.Avalonia%20%28win-x64%29.zip).

## How can I help improve it?
**Sensors and readings** come from [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor), and its team welcomes feedback and contributions.
Many motherboard manufacturers do things a bit differently. If a reading is wrong, check whether the original application shows the same.
If it does, create an [issue](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/issues) or a pull request there.

**The new interface** belongs to this fork. Please report problems with it and suggestions [here](https://github.com/MetinEryilmaz/GlanceHardwareMonitor/issues),
not to the LibreHardwareMonitor team.

### Which .NET versions are supported?

| Target | Library | Windows.Forms | Avalonia |
| --- | --- | --- | --- |
| .NET Framework 4.7.2 | ✅ | ✅ | ❌ |
| .NET Framework 4.8.1 | ✅ | ✅ | ❌ |
| .NET Standard 2.0 | ✅ | ✅ | ❌ |
| .NET 10 | ✅ | ✅ | ✅ |
| .NET 11 | ✅ | ❌ | ❌ |

## Developer information
**Integrate the library in own application**
1. Add the [LibreHardwareMonitorLib](https://www.nuget.org/packages/LibreHardwareMonitorLib/) NuGet package to your application.
2. Use the sample code below.

**Sample code**
```c#
Computer computer = new Computer
{
    IsCpuEnabled = true,
    IsGpuEnabled = true,
    IsMemoryEnabled = true,
    IsMotherboardEnabled = true,
    IsControllerEnabled = true,
    IsNetworkEnabled = true,
    IsStorageEnabled = true,
    IsPowerMonitorEnabled = true,
};

computer.Open();
computer.Accept(new UpdateVisitor());

foreach (IHardware hardware in computer.Hardware)
{
    Console.WriteLine("Hardware: {0}", hardware.Name);
    
    foreach (IHardware subhardware in hardware.SubHardware)
    {
        Console.WriteLine("\tSubhardware: {0}", subhardware.Name);
        
        foreach (ISensor sensor in subhardware.Sensors)
            Console.WriteLine("\t\tSensor: {0}, value: {1}", sensor.Name, sensor.Value);
    }

    foreach (ISensor sensor in hardware.Sensors)
        Console.WriteLine("\tSensor: {0}, value: {1}", sensor.Name, sensor.Value);
}

computer.Close();

public class UpdateVisitor : IVisitor
{
    public void VisitComputer(IComputer computer) => computer.Traverse(this);

    public void VisitHardware(IHardware hardware)
    {
        hardware.Update();
        foreach (IHardware subHardware in hardware.SubHardware)
            subHardware.Accept(this);
    }

    public void VisitSensor(ISensor sensor) { }

    public void VisitParameter(IParameter parameter) { }
}
```

**Administrator rights**

Some sensors require administrator privileges to access the data. Restart your IDE with admin privileges,
or add an [app.manifest](https://learn.microsoft.com/en-us/windows/win32/sbscs/application-manifests) file
to your project with requestedExecutionLevel on requireAdministrator.

### Used kernel drivers

- **HAWK** comes with the fully portable [BlackSharp.Driver](https://github.com/Blacktempel/BlackSharp.Driver)
  on Windows and Linux, with optional DKMS modules on Linux.
- **PawnIO** provides hardware access on Windows through the [PawnIO driver](https://github.com/namazso/PawnIO)
  and its [modules.](https://github.com/namazso/PawnIO.Modules)
  The Windows.Forms app includes a PawnIO driver installer.

In WinForms, select the driver under **Options → Hardware Driver**.

Applications using the library can set
`HardwareDriver.Kind` to `HardwareDriverKind.Hawk` or `HardwareDriverKind.PawnIo` before calling `Computer.Open()`.
Both types are in the `LibreHardwareMonitor.KernelDriver` namespace.

Close all open computer sessions before changing the selected driver or calling `HardwareDriver.Close()`.

## Warning

> [!WARNING]
> The LibreHardwareMonitor team is **not affiliated** with `librehardwaremonitor.com`, and neither is this fork.<br>
> For your safety, please avoid using that site.

## Acknowledgements

Many thanks to the LibreHardwareMonitor team and all contributors listed below. This fork is built on their work.
The original project also thanks JetBrains for providing tooling.

<a href="https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=LibreHardwareMonitor/LibreHardwareMonitor" />
</a>

## License
Glance Hardware Monitor is free and open source software licensed under MPL 2.0, like LibreHardwareMonitor.
Some parts of LibreHardwareMonitor are licensed under different terms, see
[THIRD-PARTY-LICENSES](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/master/THIRD-PARTY-NOTICES.txt).
