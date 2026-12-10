# Yearbar

Yearbar is a native Windows desktop widget for tracking how much of today, this month, and this year has elapsed. It shows three percentages, a yearly progress bar, the local year, the day of the year, and an optional count of calendar days after today. It runs offline under a standard Windows user account.

## Build and run

Install the .NET 10 SDK for Windows. The first restore downloads the official Windows SDK reference package and MSTest from NuGet. Run these commands from the repository root in PowerShell. [.NET 10 downloads](https://dotnet.microsoft.com/download/dotnet/10.0)

```powershell
dotnet build Yearbar.slnx -c Release
dotnet test -c Release --no-build
dotnet run --project src/Yearbar/Yearbar.csproj -c Release --no-build
```

The Release executable is `src/Yearbar/bin/Release/net10.0-windows10.0.19041.0/Yearbar.exe`. Keep its companion files with it. The framework-dependent build requires the .NET 10 Desktop Runtime, which the SDK includes.

## Use

- Drag the widget from its background to reposition it. Yearbar remembers the monitor and relative position within its usable desktop. A missing monitor falls back to the primary display.
- Select the close button or press `Alt+F4` to hide the widget. Select the Yearbar ring in the Windows notification area to show it. Windows may place the icon in the overflow. The ring tracks year completion, and its tooltip shows the percentage.
- Right-click the ring for **Show/Hide Widget**, **Preferences**, **Reset Position**, **About**, and **Exit**. Yearbar allows one running instance per Windows session.
- Open **Preferences** from the widget or tray to choose a system, light, or dark theme, one of five accent colors or the Windows accent, and zero to four decimal places. Windows contrast themes take precedence. You can also keep the widget on top or hide the remaining-days count. Settings are stored in `%LOCALAPPDATA%\Yearbar\settings.json`. A Phase 1 precision value is read when there is no usable settings file.
- **Position next to the taskbar** places the widget just inside the monitor's usable desktop edge. With no reserved edge, Yearbar uses the bottom-right corner. Drag to another screen to change the target display. **Reset Position** uses the primary display and honors the current taskbar positioning setting.
- **Compact strip at left of taskbar** shows a year gauge with smaller month and today readouts in a slim, always-on-top window. The year gauge and percentage start green, turn yellow past 50%, and turn red past 75%. The flat strip follows the Windows taskbar's light or dark mode, uses a solid accent tint when enabled, and sizes itself to the taskbar where its thickness is available. The ellipsis opens Preferences, where you can switch back to the full widget.
- **Show year progress in taskbar** adds a Windows taskbar button with the native progress indicator. Hiding the widget minimizes it and keeps the button active. Hover to see the annual percentage in the taskbar preview, and select the button to restore the widget.
- **Update percentages every second** uses six decimals for the year, five for the month, and four for today. The taskbar preview also updates each second when both options are enabled. The notification area tooltip keeps the configured precision and minute cadence.
- **Start with Windows** is available in a packaged MSIX installation with the Yearbar startup task declared. It starts disabled and changes only when the user saves an explicit choice. Windows can disable the task in **Settings → Apps → Startup**. The standalone build shows an explanation in Preferences.

## How progress is measured

Yearbar divides the elapsed time in each local calendar period by the time between its start and the start of the next day, month, or year. It uses UTC instants for the subtraction, so a skipped daylight-saving hour contributes no elapsed time and a repeated hour contributes time on both occurrences. The calendar counters use the local date. December 31 has zero days left.

Yearbar refreshes at the start of each minute by default, or at the start of each second when live updates are active and the widget or taskbar indicator is shown. It also refreshes when shown and on Windows clock, settings, and power-resume notifications. It samples the current clock each time, so a backward clock adjustment can reduce the displayed percentages. Percentages use the current culture, and rounding can display 100% shortly before a period ends.

## Architecture

| Project | Responsibility |
| --- | --- |
| `src/Yearbar.Core` | Calendar calculation, preference validation and storage, and display-independent placement math. |
| `src/Yearbar` | WPF widget and preferences, Windows notification and placement APIs, tray rendering, and packaged startup integration. |
| `tests/Yearbar.Core.Tests` | Calendar and time zone boundaries, preference recovery, and placement across monitor layouts. |

See [CHANGELOG.md](CHANGELOG.md) for release changes and [STORE_READINESS.md](STORE_READINESS.md) for verification, measurements, and packaging work.
