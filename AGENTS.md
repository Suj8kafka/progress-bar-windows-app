# Yearbar development guidelines

- Keep Yearbar a native Windows desktop utility built with .NET 10 LTS, WPF, and XAML. Keep production dependencies in the Windows Desktop shared framework unless the task calls for a new dependency.
- Keep calendar calculations in `Yearbar.Core`. Accept an explicit instant and time zone so tests can exercise calendar and clock behavior deterministically.
- Measure progress between the first valid instants of consecutive local calendar days, months, or years. Calculate day-of-year and days after today from the local calendar date.
- Read the current clock on each refresh. Use the dispatcher for UI updates and clean up timers, native hooks, and tray resources at shutdown.
- Use supported Windows APIs at standard user privilege. Keep user preferences in local app data so app binaries can live in a read-only MSIX installation directory.
- Use device-independent layout, system theme resources, readable typography, keyboard focus cues, and meaningful automation names.
- Keep changes within the requested phase. Preserve the app's offline operation and single-instance behavior.
- Run `dotnet build Yearbar.slnx` and `dotnet test --no-build` from the repository root before handing off. When UI behavior changes, exercise startup, dragging, close-to-hide, tray actions, precision, and exit on Windows where possible.
