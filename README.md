# <img src="LibreHardwareMonitor.Avalonia/LibreHardwareMonitor.Avalonia.UI/Assets/Brand/logo.png" alt="" width="48" align="top"> Glance Hardware Monitor

See what your PC is doing at a glance: temperatures, load, clock speeds, fans, memory, drives and network,
in a dashboard, on your desktop, on the taskbar or on top of a game.

**[Download for Windows](https://github.com/MetinEryilmaz/GlanceHardwareMonitor/releases/latest/download/GlanceHardwareMonitor.exe)** (64-bit, one file, nothing to install) · [All versions](https://github.com/MetinEryilmaz/GlanceHardwareMonitor/releases)

![The dashboard with processor, graphics card, apps, temperatures, drives and network](docs/images/dashboard.png)

## Features

### Overlay
![The overlay with FPS, processor, graphics card, VRAM, RAM, storage and network](docs/images/overlay.png)

- Opens by itself when a game starts, or any time with <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>O</kbd>
- Shows FPS without loading anything into the game
- Goes on any display and in any corner, with its own size and transparency

### Desktop widgets
![Widgets for processor, RAM, graphics card, VRAM, storage and network on the desktop](docs/images/widgets.png)

- Drag them where you want them, and keep them above other windows if you like
- They open again when the app starts

### Taskbar display
![Two rows of small readings on the taskbar](docs/images/taskbar.png)

- Two rows of live readings at the left end of the Windows taskbar
- Clicks go through it, and you can move it aside for the Windows widgets button
- Set its background, spacing and dividing lines the way you like

### What is using your PC
![A list of apps with their RAM, processor and graphics use](docs/images/apps.png)

- RAM, processor and graphics use for each app, with all its processes in one group
- **Release** takes back RAM that an app does not need right now

### Themes
![Five themes: modern dark, classic dark, classic black, modern light and same as Windows](docs/images/themes.png)

### Make it yours
- Overlay and widgets come in three detail levels: compact, standard and detailed
- Choose which parts and readings you see, and in which order
- Label parts with names, icons or your devices, such as "RTX 3080"
- Pick your own colors and fonts, and let temperatures change color as they get hotter
- Keep the app in the system tray and start it when you sign in
- Use it in English or German

<sub>The pictures show example values.</sub>

## What can it read?
- Intel and AMD processors
- NVIDIA, AMD and Intel graphics cards
- Motherboards, with their temperatures, voltages and fans
- HDD, SSD and NVMe drives
- Network cards

## Good to know
- **Windows warns about the file:** it is not signed, so Windows may say that the publisher is unknown.
- **No processor temperature:** it needs administrator rights. Click **Restart as administrator** in the app. It then loads the sensor driver that comes with it (HAWK).
- **FPS shows `--`:** no game is running, or the game does not allow the reading.
- **The game covers the overlay:** switch the game from exclusive fullscreen to a borderless window.

### Where are my settings?
```
%USERPROFILE%\AppData\LocalLow\GlanceHardwareMonitor\settings.json
```
- **Moving the app:** your settings stay. If "Start at sign-in" is on, turn it off and on again, because Windows remembers the old place.
- **Updating from version 1, 2 or 3:** put the new exe into the folder of the old one. On its first start it moves your settings to the new place.
- **Resetting everything:** exit the app from its system tray icon and delete the file.

Found a problem? [Report it here](https://github.com/MetinEryilmaz/GlanceHardwareMonitor/issues).

## Credits and license
Glance Hardware Monitor is a fork of [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor), which reads the sensors. Thanks to everyone who works on it.
The fork is independent: it is not made or supported by the LibreHardwareMonitor team.

It is free and open source under the [MPL 2.0](LICENSE). Some included parts have their own licenses, see [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.txt).
