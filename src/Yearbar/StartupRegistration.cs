using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.ApplicationModel;

namespace Yearbar;

internal readonly record struct StartupOption(bool Enabled, bool CanChange, string Explanation);

internal static class StartupRegistration
{
    private const string TaskId = "YearbarStartup";
    private const int ErrorInsufficientBuffer = 122;

    internal static async Task<StartupOption> GetAsync()
    {
        if (!HasPackageIdentity())
            return new(false, false, "Start with Windows is available in the installed MSIX edition.");

        try
        {
            return Describe((await StartupTask.GetAsync(TaskId)).State);
        }
        catch (Exception error) when (IsUnavailable(error))
        {
            return new(false, false, "Windows could not find the app's startup task.");
        }
    }

    internal static async Task<StartupOption> SetEnabledAsync(bool enabled)
    {
        try
        {
            var task = await StartupTask.GetAsync(TaskId);
            if (enabled && task.State == StartupTaskState.Disabled)
                return Describe(await task.RequestEnableAsync());

            if (!enabled && task.State == StartupTaskState.Enabled)
                task.Disable();

            return Describe(task.State);
        }
        catch (Exception error) when (IsUnavailable(error))
        {
            return (await GetAsync()) with { Explanation = "Windows could not change the startup setting." };
        }
    }

    private static StartupOption Describe(StartupTaskState state) => state switch
    {
        StartupTaskState.Enabled => new(true, true, string.Empty),
        StartupTaskState.Disabled => new(false, true, string.Empty),
        StartupTaskState.DisabledByUser => new(false, false, $"Enable {App.DisplayName} in Windows Settings under Apps > Startup."),
        StartupTaskState.EnabledByPolicy => new(true, false, "Your Windows administrator enables startup for this app."),
        StartupTaskState.DisabledByPolicy => new(false, false, "Windows policy disables startup for this app."),
        _ => new(false, false, "Windows could not read the startup setting.")
    };

    private static bool IsUnavailable(Exception error) => error is COMException or ArgumentException or
        UnauthorizedAccessException or InvalidOperationException or FileNotFoundException;

    private static bool HasPackageIdentity()
    {
        uint length = 0;
        return GetCurrentPackageFullName(ref length, IntPtr.Zero) == ErrorInsufficientBuffer;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern int GetCurrentPackageFullName(ref uint length, IntPtr name);
}
