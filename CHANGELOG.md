# Changelog

## Unreleased

- Added an optional compact year progress strip beside the left end of the taskbar.
- Added green, yellow, and red year progress colors to the compact strip, with smaller month and today percentages beside the year gauge.
- Matched the compact strip to the Windows taskbar's color mode, accent tint, and height where available.
- Added optional year progress on the native Windows taskbar button. The indicator stays active while the widget is minimized.
- Added optional second-by-second updates with six yearly, five monthly, and four daily decimal places.

## 0.2.0

- Added a live year-completion tray ring and a menu for widget visibility, preferences, resetting position, About, and Exit.
- Added system, light, and dark themes, accent presets, optional always-on-top, and a remaining-days toggle.
- Added atomic per-user preferences with migration of the Phase 1 precision setting.
- Restores widget placement across launches and adjusts to changes in monitor work area, resolution, and DPI. Added optional taskbar-adjacent placement.
- Added opt-in Windows startup integration for an MSIX installation that declares the Yearbar startup task.
- Added unit coverage for preference recovery, monitor placement, and timezone changes.

## 0.1.0

- Introduced the native Yearbar widget with daily, monthly, and yearly progress, local calendar counters, and minute refreshes.
- Added a single-instance notification area app, configurable precision, and close-to-hide behavior.
