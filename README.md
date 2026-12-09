# Yearbar

Yearbar is a small native Windows desktop widget that shows how much of today, this month, and this year has elapsed. It displays all three percentages, a yearly progress bar, the local year, the day of the year, and the number of calendar days after today. Yearbar runs offline under a standard Windows user account.

## Build and run

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) for Windows. The first restore downloads the MSTest packages from NuGet. Run these commands from the repository root in PowerShell.

```powershell
dotnet build Yearbar.slnx
dotnet test --no-build
dotnet run --project src/Yearbar/Yearbar.csproj --no-build
```

The Debug build produces `src/Yearbar/bin/Debug/net10.0-windows/Yearbar.exe`. Run the executable with its companion files and the .NET 10 Desktop Runtime installed. The SDK includes this runtime.

## Use

- Drag the widget from its background to reposition it.
- Select the close button or press `Alt+F4` to hide it. Select the Yearbar icon in the Windows notification area to show it again. Windows may place the icon in the notification area overflow.
- Right-click the icon for **Show Yearbar**, **Hide Yearbar**, **Decimal places**, and **Exit**. Decimal places range from 0 to 4 and default to 2. The selection is stored in `%LOCALAPPDATA%\Yearbar\precision.txt`.
- Yearbar allows one running instance per Windows session.

## How progress is measured

Yearbar divides the elapsed time in each local calendar period by the time between its start and the start of the next day, month, or year. It uses UTC instants for the subtraction, so a skipped daylight-saving hour contributes no elapsed time and a repeated hour contributes time on both occurrences. The calendar counters use the local date. December 31 has zero days left.

The widget refreshes at the start of each minute, when shown, and on Windows clock, settings, and power-resume notifications. It samples the current clock each time, so a backward clock adjustment can reduce the displayed percentages. All three percentages use the same precision setting and current culture. Rounding can display 100% shortly before a period ends.

## Architecture

| Project | Responsibility |
| --- | --- |
| `src/Yearbar.Core` | Calendar and elapsed-time calculation from an instant and a time zone. |
| `src/Yearbar` | Native WPF widget, per-monitor DPI manifest, minute timer, Windows notifications, and the Windows Forms notification-area component. |
| `tests/Yearbar.Core.Tests` | MSTest cases for ordinary and leap years, daylight-saving transitions, local New Year, and clock corrections. |

The app uses Windows Desktop framework components and keeps writable state in the user's local app data. Phase 1 ships as a standard desktop executable. MSIX packaging and Microsoft Store submission are future work.
