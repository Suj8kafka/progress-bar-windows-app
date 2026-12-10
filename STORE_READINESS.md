# Microsoft Store readiness

## Application status

Phase 2 is a Windows desktop Release build. The application runs with standard user privileges, stores its preferences in local app data, and uses the local clock and Windows desktop APIs. It has no backend, accounts, telemetry, or advertisements. The packaged startup integration uses `StartupTask` to read Windows startup state and changes it only when the user saves an explicit choice.

## Verification

- Release build with .NET SDK 10.0.405 completed with zero warnings and errors. All 34 MSTest cases passed.
- Calendar tests cover common and leap years, December 31 to January 1, daylight-saving gaps and repeated hours, local time zone changes, and backward clock corrections.
- Settings tests cover missing and corrupt files, invalid values, Phase 1 migration, and persistence. Placement tests cover negative virtual-screen coordinates, resized work areas at simulated 150% and 200% scaling, detached-monitor fallback, and taskbar edges.
- Windows smoke checks exercised a real Release launch, PerMonitorV2, the progress bar's UI Automation range, duplicate launch rejection, and simulated clock and power-resume notifications. An isolated UI run exercised theme switching, dynamic tray updates, preferences, positioning across two attached displays, simulated display-change recovery, and tray hide, show, and exit.

### Performance sample

One framework-dependent x64 Release run on Windows 11 build 26200 with two displays, both at 96 DPI. The launch measurement started before the process was launched and ended when Windows reported its window visible. Windows process counters were sampled with the widget visible and without interaction.

| Metric | Observed |
| --- | --- |
| Launch to visible window | 1,314 ms |
| CPU time during 30.01 s of visible idle | 171.9 ms |
| Working set at end of sample | 173.9 MiB |
| Private memory at end of sample | 102.4 MiB |
| Release output size, excluding the installed Desktop Runtime | 24.51 MiB |

This single sample includes Windows Desktop runtime overhead. Additional hardware and packaged builds can produce different results.

## Packaging and submission work

1. Use the owner-authorized Partner Center reservation to obtain the package name and publisher identity. Build an MSIX with the real identity, the Windows desktop entry point, and the correct display assets. Choose supported processor architectures and ensure the .NET Desktop runtime is either bundled or available as a prerequisite. [Microsoft packaging and publishing guide](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/publish-first-app)
2. Add the startup snippet below under the packaged desktop application's `Extensions` element. Its `Executable` is relative to the package root and should match the package layout. Use `YearbarStartup` to match the code and keep `Enabled` false for opt-in behavior. [Windows desktop startup extension](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/desktop-to-uwp-extensions)
3. Sideload a signed test package. Verify install, update, and uninstall, startup opt-in and opt-out across sign-ins, and the Windows startup override. Verify high contrast, keyboard and screen-reader flows, a physical monitor disconnect, transitions between displays with different scaling, and a physically offline session. Run the applicable Windows App Certification Kit tests on the package. [Microsoft Store readiness checklist](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist)
4. Prepare screenshots, Store logo assets, description, support information, ratings, and the packaged desktop app's privacy policy URL. Review the complete listing and the current Store submission checklist before a future submission. [MSIX submission requirements](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/create-app-submission)

The startup extension uses the `desktop` namespace `http://schemas.microsoft.com/appx/manifest/desktop/windows10`.

```xml
<desktop:Extension Category="windows.startupTask"
                   Executable="Yearbar.exe"
                   EntryPoint="Windows.FullTrustApplication">
  <desktop:StartupTask TaskId="YearbarStartup"
                      Enabled="false"
                      DisplayName="Yearbar" />
</desktop:Extension>
```
