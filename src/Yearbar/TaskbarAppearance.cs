using System;
using System.Runtime.InteropServices;
using System.Security;
using System.Windows.Media;
using Microsoft.Win32;
using Windows.UI.ViewManagement;

namespace Yearbar;

internal static class TaskbarAppearance
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    internal static Color ReadBackground(bool fallbackDark)
    {
        bool dark = fallbackDark;
        try
        {
            using var settings = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            if (settings?.GetValue("SystemUsesLightTheme") is int lightMode)
                dark = lightMode == 0;

            // Read the shell's accent toggle, separate from the DWM title-bar setting.
            if (dark && settings?.GetValue("ColorPrevalence") is 1)
            {
                var accent = new UISettings().GetColorValue(UIColorType.AccentDark2);
                return Color.FromRgb(accent.R, accent.G, accent.B);
            }
        }
        catch (Exception error) when (error is UnauthorizedAccessException or SecurityException or COMException)
        {
            // Restricted or unavailable personalization settings still allow the base palette.
        }

        return dark ? Color.FromRgb(31, 31, 31) : Color.FromRgb(243, 243, 243);
    }

    internal static Color ReadableText(Color background, Color desired, Color fallback)
    {
        double backgroundLuminance = Luminance(background);
        for (int step = 0; step < 8; step++)
        {
            Color candidate = Mix(desired, fallback, step / 8d);
            double foregroundLuminance = Luminance(candidate);
            double contrast = (Math.Max(backgroundLuminance, foregroundLuminance) + 0.05) /
                (Math.Min(backgroundLuminance, foregroundLuminance) + 0.05);
            if (contrast >= 4.5)
                return candidate;
        }

        return fallback;
    }

    internal static Color Mix(Color from, Color to, double amount) => Color.FromRgb(
        (byte)Math.Round(from.R + (to.R - from.R) * amount),
        (byte)Math.Round(from.G + (to.G - from.G) * amount),
        (byte)Math.Round(from.B + (to.B - from.B) * amount));

    internal static double Luminance(Color color) =>
        0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

    private static double Linear(byte component)
    {
        double value = component / 255d;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
