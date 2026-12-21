# Windows PowerPlan Switcher

A fast, lightweight, portable Windows app to instantly switch power plans, manage Windows 11 Power Modes, toggle Keep Awake, and customize plan settings right from your system tray or a clean interface.

<p align="center">
  <img src="Assets/appicon.png" alt="PowerPlan Switcher Interface" width="150" style="border-radius: 12px; box-shadow: 0 8px 30px rgba(0,0,0,0.3);" />
</p>

<p align="center">
  <a href="https://github.com/nipunyatawara-dev/windows-powerplan-switcher/releases/latest">
    <img src="Assets/download-button.svg" alt="Download for Windows" width="200" />
  </a>
</p>

<p align="center">
  <a href="https://github.com/nipunyatawara-dev/windows-powerplan-switcher/releases"><img src="https://img.shields.io/github/downloads/nipunyatawara-dev/windows-powerplan-switcher/total?color=blue" alt="Downloads" /></a> <a href="https://github.com/nipunyatawara-dev/windows-powerplan-switcher/releases"><img src="https://img.shields.io/github/v/release/nipunyatawara-dev/windows-powerplan-switcher?color=orange" alt="Latest Release" /></a> <a href="https://github.com/nipunyatawara-dev/windows-powerplan-switcher"><img src="https://img.shields.io/badge/platform-Windows-blue" alt="Platform" /></a>
</p>

---

## Features

* **Fully Portable (Single File, ~265 KB)**: Just download and run `PowerPlan Switcher.exe` — no installer, no setup, and no extra files required. Optionally switch between Windows Registry and portable JSON (`PowerPlanSwitcher.config.json`) storage with one click.
* **Dynamic Custom & OEM Power Plans**: Automatically discovers and lists custom or manufacturer power schemes alongside Power Saver, Balanced, High Performance, and Ultimate Performance.
* **Windows 11 Power Mode Support**: Switch Windows 11 Power Mode overlays (*Best Power Efficiency*, *Balanced*, *Best Performance*) directly from the system tray submenu.
* **Keep Awake (Caffeine) Toggle**: Click the coffee mug icon in the header (or right-click / use the tray menu) to prevent display sleep and system standby indefinitely or on a timer (`30m`, `1h`, `2h`).
* **Expanded Plan Settings Editor**: Click the edit icon on any plan (or press `E` / `F2`) to customize Display, Sleep, and Hibernate timeouts (with custom minute values), CPU Min/Max Processor State sliders, Lid Close Action on laptops, and Reset to Defaults — applied immediately via native Win32 `powrprof.dll` APIs.
* **Tray-Anchored Flyout Mode & Quick Tray Access**: Single-click the tray icon to open the switcher (optionally anchored near your taskbar as an auto-hiding flyout), or right-click for instant plan, Power Mode, and Keep Awake controls.
* **"Ultimate Performance" Auto-Unlock**: Automatically detects and unlocks Windows' hidden Ultimate Performance scheme across all Windows locales.
* **Ultra-Lightweight & Zero Polling**: Uses native Win32 event watchers instead of background polling — `0%` idle CPU usage and under `3 MB` RAM while idling in the system tray.
* **Modern Windows UI & High-DPI Support**: Real-time Windows Light & Dark mode adaptation (including title bar, tray menu, and tooltips), Per-Monitor V2 DPI scaling, keyboard navigation, and dynamic taskbar & tray icons.

---

## Application UI

<p align="center">
  <img src="Assets/dark-screenshot.png" alt="PowerPlan Switcher Dark Mode" width="380" />
  &nbsp;&nbsp;&nbsp;
  <img src="Assets/light-screenshot.png" alt="PowerPlan Switcher Light Mode" width="380" />
</p>

<p align="center">
  <img src="Assets/edit-plan-dark.png" alt="Edit Plan Settings Dialog" width="380" />
</p>

---

## How to Use

1. Head over to the **[Releases](https://github.com/nipunyatawara-dev/windows-powerplan-switcher/releases/latest)** page.
2. Download `PowerPlan Switcher.exe`.
3. Double-click the file to launch it!

*Tips:*
* Enable **Start with Windows (Minimized)** to run silently in your system tray at login.
* Enable **Tray Flyout Mode** to dock the window cleanly near your taskbar and auto-hide when clicking away.
* Right-click the **Keep Awake** mug icon to pick a timed preset (`30m`, `1h`, `2h`) or toggle indefinitely with a left-click.

---

## Building from Source

No Visual Studio or .NET SDK install is required — the build script compiles directly using Windows' built-in `.NET Framework 4.x` C# compiler (`csc.exe`):

```powershell
.\build.ps1
```

This compiles `src/` into a standalone `PowerPlan Switcher.exe` in the repository root.

---

## Changelog

See [CHANGELOG.md](CHANGELOG.md) for detailed release history and changes.

---

## License

This project is open-source and available under the MIT License.
