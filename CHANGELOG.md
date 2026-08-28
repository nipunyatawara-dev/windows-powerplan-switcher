# Changelog

All notable changes to the Windows PowerPlan Switcher will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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
