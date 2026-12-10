# Yearbar development guidelines

- Keep Yearbar a native Windows desktop utility built with .NET 10 LTS, WPF, and XAML. Keep production dependencies in the Windows Desktop shared framework unless the task calls for a new dependency.
- Keep calendar calculations in `Yearbar.Core`. Accept an explicit instant and time zone so tests can exercise calendar and clock behavior deterministically.
- Measure progress between the first valid instants of consecutive local calendar days, months, or years. Calculate day-of-year and days after today from the local calendar date.
- Read the current clock on each refresh. Use the dispatcher for UI updates and clean up timers, native hooks, and tray resources at shutdown.
- Use supported Windows APIs at standard user privilege. Persist user preferences atomically in local app data and retain the Phase 1 precision migration. Keep install directories read-only at runtime.
- Use work areas and native pixel coordinates for cross-monitor placement. Let WPF handle per-monitor DPI layout and rerun placement after display, work-area, or DPI changes. Keep taskbar-adjacent placement within the usable desktop.
- Use packaged `StartupTask` for Windows startup. Keep its manifest default disabled, change it only on explicit user action, and defer to Windows when the user or policy controls it.
- Use device-independent layout, system theme resources, readable typography, keyboard focus cues, and meaningful automation names.
- Preserve offline operation and one instance per Windows session. Obtain any Store identity from Partner Center when the owner authorizes packaging or submission.
- Run `dotnet build Yearbar.slnx -c Release` and `dotnet test -c Release --no-build` from the repository root before handing off. Exercise Windows UI paths where possible and identify hardware or packaged cases that remain unverified. Record performance with a sampling interval, environment, and measurement method.
