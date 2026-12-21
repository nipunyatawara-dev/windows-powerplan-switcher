# Changelog

All notable changes to the Windows PowerPlan Switcher will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.3.0] - 2026-12-21

### Added
- **Dynamic Custom & OEM Power Plans**: Automatically discovers and lists custom or manufacturer power schemes alongside Windows' built-in plans in the main window and system tray.
- **Windows 11 Power Mode Support**: Switch Windows 11 Power Mode overlays (Best Power Efficiency, Balanced, Best Performance) directly from the system tray submenu.
- **Keep Awake (Caffeine) Toggle**: Added a compact icon-only Keep Awake button in the header and tray menu (with indefinite and 30m / 1h / 2h timed presets) to keep the display and system awake.
- **Expanded Plan Settings Editor**: Upgraded the Edit Plan Settings dialog with *Sleep & Display* (Display, Sleep, Hibernate, and custom minute inputs) and *CPU & Power* (Min/Max Processor State sliders, Lid Close Action on laptops, and Reset Defaults) tabs, hiding battery controls automatically on desktop PCs.
- **Tray-Anchored Flyout Mode & Portable Config**: Added an option to anchor the app near the taskbar as a flyout that auto-hides on focus loss, plus one-click switching between Windows Registry and portable JSON (`PowerPlanSwitcher.config.json`) config storage.
- **Keyboard Navigation & Theme-Aware Tooltips**: Added full keyboard navigation with focus rings and tooltips that match Dark Mode and Light Mode.

### Improved
- **Zero-Polling Event Architecture**: Replaced 2-second `powercfg.exe` polling with native Win32 power and registry notifications, reducing idle CPU usage to 0%.
- **Ultra-Low Memory & Binary Size**: Reduced standalone `.exe` size from ~2 MB to ~265 KB, added idle tray working-set trimming, and eliminated GDI/USER handle leaks.
- **UI & High-DPI Polish**: Added Per-Monitor V2 DPI scaling, seamless Windows 11 title bar color matching, live timeout summaries on each card, borderless 3D crystal icons, animated toggle switches, and single left-click tray opening.
- **Modular Codebase**: Refactored the app into modular `Core`, `Theme`, `Controls`, and `UI` source files with hardened build checks.

### Fixed
- **Light Mode Tray Menu**: Fixed the tray context menu staying in dark theme when launched in Light Mode.
- **Single-Instance & Minimized Close**: Launching a second instance now reliably activates the running window, and closing after `--minimized` startup exits cleanly when Minimize to Tray is off.
- **Non-English Ultimate Performance Unlock**: Replaced English text parsing with native `powrprof.dll` scheme enumeration and duplication.
- **Error Handling & Startup Toggle**: Added clear Win32 error feedback for unavailable/Modern Standby plans and automatic toggle revert if changing "Start with Windows" fails.

---

## [1.2.0] - 2026-08-28

### Added
- **Plan Timeout Customization**: Added an interactive edit button on each power plan card allowing users to configure idle timeouts directly.
- **Edit Plan Settings Dialog**: A theme-adaptive (Dark & Light mode) modal window to adjust:
  - **Turn off display after**: Configurable timeouts for *On Battery* and *Plugged In* (1 min up to 5 hours, or Never).
  - **Put computer to sleep after**: Configurable timeouts for *On Battery* and *Plugged In* (1 min up to 5 hours, or Never).
- **Direct Windows Power Scheme Integration**: Added Win32 `powrprof.dll` APIs to read and write timeouts directly to Windows power schemes, applying changes immediately without restarting or switching schemes.

---

## [1.1.0] - 2026-06-01

### Fixed
- **Startup Minimized Bug**: App now starts completely minimized to the system tray on Windows boot without opening a window on the desktop.
- **Title Bar Theme Bug**: The native Windows title bar now matches the system's dark/light mode immediately upon opening from tray.
- **Toggle State Sync**: Fixed an issue where the "Start with Windows" toggle occasionally displayed the wrong state due to drive letter casing.

---

## [1.0.0] - 2026-06-01

### Added
- Initial portable standalone release of PowerPlan Switcher for Windows.
- Quick plan switching between Power Saver, Balanced, High Performance, and Ultimate Performance.
- Dynamic system tray context menu and interactive taskbar icon matching active plan.
- Auto-unlocking of hidden "Ultimate Performance" power plan.
- Windows Light & Dark mode support with real-time OS theme detection.
