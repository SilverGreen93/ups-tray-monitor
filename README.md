# UPS Tray Monitor

[![GitHub release (latest by date)](https://img.shields.io/github/v/release/SilverGreen93/ups-tray-monitor)](https://github.com/SilverGreen93/ups-tray-monitor/releases/latest) [![Downloads (Latest Release)](https://img.shields.io/github/downloads/SilverGreen93/ups-tray-monitor/latest/total?label=latest%20release%20downloads)](https://github.com/SilverGreen93/ups-tray-monitor/releases/latest) ![GitHub all releases](https://img.shields.io/github/downloads/SilverGreen93/ups-tray-monitor/total?label=total%20downloads)

A small Windows system-tray application that shows the status of a USB-connected
UPS: battery level, input voltage, output load and power. No vendor software
required.

![screenshot](assets/screenshot.png?raw=true)

## UPS Compatibility

The following UPS models are confirmed working: [nJoy Cadu series](https://www.njoy.global/products/seria-cadu/overview), [nJoy Keen series](https://www.njoy.global/products/seria-keen/overview).

More UPS models and brands should be compatible, even though they are not tested. If you want to contribute, please open an Issue, with the make, model and the output of `ups-tray-monitor --dump` and specify if it works or there are any issues.

## Features

- **Tray icon** (drawn at runtime, no `.ico` file) whose color reflects the state:
  green = on line, amber = on battery, red = critical, gray = no data.
- **Hover** over the tray icon → tooltip with status, battery, voltage, load,
  power and runtime (Windows tooltip limit: 128 characters).
- **Left-click** the tray icon → popup window with the same information in
  detail (battery bar, model, data source, last update time). The UI follows the
  Windows light/dark application theme and updates when that theme changes.
- **Right-click** → menu with *Show details*, *Refresh now*, *Start at Windows
  startup* and *Exit*.
- **Power override** – if the UPS reports a load but no measured power (Power is
  `—` or only a rated-power estimate), double-click the Power value in the popup
  to set the UPS's maximum power in watts; Power is then computed as
  `max W × load %`, replacing whatever rated power the UPS (or its firmware)
  reports. The Power value turns **orange** while the custom value is in use,
  and the dialog shows the UPS's own rated W/VA for reference. The setting
  persists across restarts (`%APPDATA%\ups-tray-monitor\settings.json`); the
  dialog's *Reset* button clears it and falls back to whatever the UPS reports.
- **Device name** – double-click the large UPS name in the popup to set a custom
  name. It persists across restarts in `%APPDATA%\ups-tray-monitor\settings.json`;
  the dialog's *Reset* button (or an empty name) restores the UPS-reported model.
- Polls the UPS every 5 seconds in the background; single instance.

## Requirements

- Windows 10/11 (64-bit)
- .NET 10 runtime (the app targets `net10.0-windows`).
  If you build it yourself, the .NET 10 SDK (or a newer SDK that can target .NET 10) is needed.

## Build

```powershell
dotnet build
```

## Installer (MSI)

```powershell
pwsh installer\build.ps1
```

Requires the [WiX Toolset v5](https://wixtoolset.org/) CLI (`wix`) on the PATH
(`dotnet tool install -g wix`) plus its UI extension for the setup dialogs
(`wix extension add -g WixToolset.UI.wixext`). The script reads the version
from the project file, publishes a framework-dependent x64 build and produces
a single small MSI in `installer\dist\ups-tray-monitor-<version>.msi`.

The installer is **per-user**: it installs into `%LOCALAPPDATA%\Programs\UPS
Tray Monitor`, adds a Start Menu shortcut, needs no admin rights, and registers
in the current user's *Apps & features*. It requires the **.NET 10 Desktop
Runtime (x64) or newer**; if that is missing the install stops with a clear
message and a download link.

It shows a simple Next → Install → Finish wizard, starts the app automatically
when the install finishes, and running it again automatically upgrades an
existing installation (even the same version; rerunning the exact same file
offers Repair/Remove instead).

## Run

```powershell
# Tray application (default)
dotnet run --project src\UpSTrayMonitor\UpSTrayMonitor.csproj

# Or the built executable
src\UpSTrayMonitor\bin\Debug\net10.0-windows\ups-tray-monitor.exe
```

### Useful command-line modes

```powershell
--once       Read one UPS sample, print it, exit (exit code 2 = no data found)
--console    Print a sample every 5 s (Ctrl+C to stop)
--dump       List every standard UPS HID usage exposed by HID devices on this machine
--screenshot [file] [online|battery|critical|nodata]
             Save a PNG of the details window with sample data
--help       Show help
```

## How it reads the UPS

Data sources are queried in this order and merged (first source wins per field):

1. **HID (USB)** – reads the standard UPS "Battery Status" HID usage page
   (0xFF) directly from the USB device: battery charge %, discharging flag,
   input voltage, output load %, active/apparent power, remaining runtime.
   Works with most UPS vendors (APC, CyberPower, Eaton, Tripp Lite,
   PowerExpert, …) without installing anything.
2. **WMI** – `UPS` / `UPSBattery` classes in `root\CIMV2\Power`, available
   when the UPS (or vendor software) installs a WMI-capable UPS driver.
3. **System power** – `GetSystemPowerStatus`, used only when the OS actually
   reports a battery/UPS power source (a plain desktop reports "no battery"
   and is ignored, so it will never fake a UPS status).

If nothing reports data, the app shows a gray "no data" state instead of
guessing.

## Troubleshooting

- **No data at all** – run `--dump` and check that your UPS appears with
  usages like `0x0B Battery Pack Charge`, `0x14 Input Mains Voltage`,
  `0x17 Output Load`. If your UPS uses non-standard usages, tell the vendor
  or check Device Manager that the UPS is recognized as a HID device.
- **Power shows `—` but load works** – the UPS reports neither watts nor VA
  (and no rated power to derive watts from). Double-click the Power value in
  the popup and enter the UPS's maximum power in watts; Power is then
  estimated from the load percentage.
- **Laptop battery shown instead of UPS** – the fallback source reports the
  system battery; plug in the UPS (sources 1-2 take priority automatically).
- **Uncaught error while the app is running** – errors are logged to
  `%TEMP%\ups-tray-monitor\error.log`.

## Start at login (optional)

Tick **Start at Windows startup** in the tray menu. The app writes a value under
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run` pointing at the running
`.exe`; unticking the option removes it. (No admin rights needed.) On the very
first run - before any settings file exists - the option is on by default.

The menu item always mirrors the real registry state: if you disable the entry
externally (Task Manager or Settings write a `StartupApproved` marker instead of
deleting the Run value), the checkbox shows unticked the next time you open the
tray menu, and ticking it again re-enables the entry for real.

Alternatively, do it manually:

1. Press `Win+R`, type `shell:startup`, press Enter.
2. Drop a shortcut to `ups-tray-monitor.exe` (or a `dotnet.exe` shortcut with
   `exec <path>\ups-tray-monitor.dll`) into that folder.

## Project layout

```
src\UpSTrayMonitor\
├── Program.cs                     Entry point + CLI modes + crash logging
├── AppSettings.cs                 Persisted power and device-name settings
├── UpsModel.cs                    UpsState / UpsSample / UpsStatus
├── Providers\
│   ├── IUpsProvider.cs            Provider contract
│   ├── UpsMonitor.cs              Merges all providers into one sample
│   ├── HidUpsProvider.cs          USB HID reader (SetupAPI + hid.dll P/Invoke)
│   ├── WmiUpsProvider.cs          WMI UPS / UPSBattery classes
│   └── SystemPowerProvider.cs     GetSystemPowerStatus fallback
└── Tray\
    ├── TrayApplicationContext.cs  NotifyIcon, polling loop, context menu
    ├── StartupManager.cs          "Start at Windows startup" registry toggle
    ├── InputDialog.cs             Small themed number/text prompt
    ├── DetailsForm.cs             Popup window shown on left-click
    ├── StatusIcon.cs              Runtime-drawn tray icon (battery glyph)
    ├── ThemeBinding.cs            Live theme updates for open forms
    ├── UpsColorTable.cs           Themed tray context-menu colors
    ├── UpsPresentation.cs         Shared colors, status text, tooltip builder
    └── WindowsTheme.cs            Windows theme detection and change notifications
```
