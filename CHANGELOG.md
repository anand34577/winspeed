# Changelog

All notable changes to WinSpeed are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [semantic versioning](https://semver.org/).

## [Unreleased]

## [1.1.0] - 2026-12-23

### Improved
- A cleaner, more modern look in light and dark: switches, rounded buttons and inputs, themed drop-downs and date pickers, roomier tables, and one consistent style on every page.
- The window has its own title bar that matches the light or dark theme. Dragging, snapping, edge resizing and double-click to maximise work as before.
- The window opens about four times faster, and the settings pages appear without a noticeable wait.
- Subtle motion for the page selection, switches, buttons and the speed-test dial. It follows the Windows "Animation effects" setting.
- Better in small windows and on small screens: the window never opens larger than the screen, the navigation shrinks to icons, and numbers shrink instead of being cut off.
- Empty tables explain what will appear there, and cut-off text on a tile shows in full when you point at it.

### Fixed
- Scrolling a settings page with the mouse wheel no longer changes the option under the pointer.
- The reason a speed test failed stays visible instead of being replaced by the previous result.
- Usage history and settings are no longer lost if another program (antivirus, backup, sync) has the file locked when WinSpeed starts, or if the PC loses power while saving.
- Changing something in the tray menu, dragging the meter or using the hotkey while the WinSpeed window is open is no longer undone by the next change on the settings pages.
- A setting changed just before closing the window or exiting is now saved.
- WinSpeed no longer reports "Offline" on networks that block ping: it also tries a normal connection before deciding.
- No more "connection lost" and "restored" notifications at every sign-in while Wi-Fi is still connecting.
- With connection monitoring off, the online/offline status now keeps following Windows instead of staying at its first value.
- A speed test no longer hangs when the connection drops, and a busy or refusing server gives an error instead of a wrong result.
- Keeping history for less than a month no longer makes the monthly data limit forget part of the billing period.
- Switching on privacy mode also masks a public IP address that was already looked up.
- "Refresh" on the Connection page no longer drops a moment of traffic from the usage totals.
- "Today", "Last 7 days" and the other ranges move on at midnight while the window is open.
- Importing a file that isn't a WinSpeed settings file shows an error instead of resetting everything, and a failed export is reported.
- An imported or restored theme applies immediately.
- Clicking a notification always opens what that notification is about.
- With an auto-hiding taskbar, a maximised window no longer counts as full-screen and hides the meter.
- A meter position saved on a larger display can no longer leave the meter off-screen.
- Colours written as `#RRGGBB` in settings.ini are accepted instead of becoming invisible.
- Updating with the installer keeps your current "Start with Windows" choice, and a silent uninstall no longer waits for an answer.

### Added
- Up and Down arrow keys move between pages, and the welcome screen can be used with the keyboard.
- The "Last hour" graph now covers a full hour at every update interval.

### Changed
- Secure connections use TLS 1.2 only; older protocols are no longer offered.

## [1.0.5] - 2026-10-29

### Fixed
- A non-numeric font size in a hand-edited settings file is replaced with the default.
- A custom update interval from settings.ini is kept instead of snapping to 0.25 s when another setting is changed.
- Changing an unrelated setting no longer rewrites the monthly data limit (for example 1000 MB becoming 1024 MB) or repeats the "hotkey unavailable" warning.
- "Copy details" no longer fails when another app is holding the clipboard.
- A ping or speed test that finishes while WinSpeed is closing no longer touches already-closed windows, and the shared HTTP client is created safely from multiple threads.

## [1.0.4] - 2026-10-25

### Changed
- Internal only: added automated tests for unit formatting, settings loading, hotkey parsing and usage history, and CI now runs them. The app itself is unchanged.

## [1.0.3] - 2026-10-25

### Fixed
- A failed update check (for example while offline) no longer counts as done for the day; WinSpeed tries again on the next check.
- An out-of-range value in a hand-edited settings file (such as a negative data cap or an unknown display mode) is replaced with the default instead of causing odd behaviour.
- A hotkey entered as a bare number in settings.ini is rejected instead of being registered as an unrelated key.
- No update-check notification or dialog is attempted while WinSpeed is closing.

## [1.0.2] - 2026-10-20

### Fixed
- The meter no longer draws on top of other apps' taskbar widgets or newly added tray items; it moves aside to make room.
- The meter no longer shows through windows that are stacked above the taskbar (an app dragged over it, a topmost tool); it hides until they move away.
- The meter now follows taskbar layout changes within a fraction of a second instead of waiting for the next speed sample.

## [1.0.1] - 2026-10-17

### Fixed
- The meter no longer blinks off and back on when you open the tray's hidden-icons menu (^), click the taskbar, or open Start, search or the calendar.

### Changed
- Runs on every Windows 10 release from version 1607 and on all of Windows 11 with nothing to install. WinSpeed now needs only .NET Framework 4.6.2, which these versions include, and it is still a single exe with no extra DLLs. On the rare system without it, setup explains what to install instead of failing to start.

## [1.0.0] - 2026-10-17

First public release.

### Taskbar meter
- Live download and upload speed on the taskbar, next to the tray, on the left side, or as a floating desktop widget.
- Show download and upload separately, combined, both plus total, or only one of them; stacked or on one line.
- Automatic byte or bit units, or a fixed unit; 1024 or 1000 multiplier; standard, compact or IEC labels; automatic or fixed decimals.
- Custom labels, any font, automatic light/dark text colour, custom colours, background with adjustable opacity.
- Optional mini speed graph, ping on the meter, red offline dot, colour highlight above a speed threshold, and hide-when-idle.
- Drag to move, lock position, click-through, and auto-hide during full-screen apps and with an auto-hiding taskbar.
- Live-speed tray icon, tooltip with peak speed, usage, ping and active adapters.

### App
- New main window with Overview, Speed test, Data usage, Connection, Meter & display, Settings and About pages, in light and dark themes (follows Windows by default).
- Built-in speed test (download, upload, ping, jitter) using Cloudflare's speed-test network, with history and CSV export.
- Data usage history per hour, day, month or year, filterable by adapter, with drill-down, bar chart and CSV export.
- Monthly and daily data limits with billing-cycle day and notifications at a chosen percentage and at 100 %.
- Latency, jitter and packet-loss monitoring with notifications when the internet goes down and comes back.
- Public IP, ISP and location lookup on request; full details for every network adapter.
- Automatic counting of physical adapters only (VPN and virtual adapters skipped to avoid double counting), or a hand-picked list.
- Privacy mode that masks IP and MAC addresses on screen.
- Welcome screen on first run; all settings apply instantly; export and import settings.
- Global show/hide hotkey, configurable click actions, start with Windows, daily update check.
- Command-line switches for every page plus `--run-speedtest` for scheduled tests.
- Per-user installer (no admin rights) and portable zip.

[Unreleased]: https://github.com/anand34577/winspeed/compare/v1.1.0...HEAD
[1.1.0]: https://github.com/anand34577/winspeed/compare/v1.0.5...v1.1.0
[1.0.5]: https://github.com/anand34577/winspeed/compare/v1.0.4...v1.0.5
[1.0.4]: https://github.com/anand34577/winspeed/compare/v1.0.3...v1.0.4
[1.0.3]: https://github.com/anand34577/winspeed/compare/v1.0.2...v1.0.3
[1.0.2]: https://github.com/anand34577/winspeed/compare/v1.0.1...v1.0.2
[1.0.1]: https://github.com/anand34577/winspeed/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/anand34577/winspeed/releases/tag/v1.0.0
