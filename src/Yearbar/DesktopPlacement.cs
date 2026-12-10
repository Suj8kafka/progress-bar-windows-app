using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Yearbar.Core;

namespace Yearbar;

internal static class DesktopPlacement
{
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpNoOwnerZOrder = 0x0200;
    private const uint AbmGetTaskbarPos = 0x00000005;

    internal static DisplayArea[] GetDisplays() => Screen.AllScreens.Select(ToDisplay).ToArray();

    internal static DisplayArea GetDisplay(nint window) => ToDisplay(Screen.FromHandle(window));

    internal static Rectangle GetBounds(nint window) => GetWindowRect(window, out var rect)
        ? Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom) : Rectangle.Empty;

    internal static int GetTaskbarThickness(DisplayArea display)
    {
        if (display.IsPrimary)
        {
            var data = new AppBarData { Size = (uint)Marshal.SizeOf<AppBarData>() };
            if (SHAppBarMessage(AbmGetTaskbarPos, ref data) != 0)
            {
                int thickness = Math.Min(data.Bounds.Right - data.Bounds.Left, data.Bounds.Bottom - data.Bounds.Top);
                if (thickness > 0)
                    return thickness;
            }
        }

        Rectangle screen = display.Bounds;
        Rectangle work = display.WorkArea;
        return Math.Max(Math.Max(work.Top - screen.Top, screen.Bottom - work.Bottom),
            Math.Max(work.Left - screen.Left, screen.Right - work.Right));
    }

    internal static void Move(nint window, Point point)
    {
        if (GetBounds(window).Location != point)
            SetWindowPos(window, 0, point.X, point.Y, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpNoOwnerZOrder);
    }

    private static DisplayArea ToDisplay(Screen screen) => new(screen.DeviceName, screen.Bounds, screen.WorkingArea, screen.Primary);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangle
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public uint Size;
        public nint Window;
        public uint CallbackMessage;
        public uint Edge;
        public NativeRectangle Bounds;
        public nint Parameter;
    }

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern nuint SHAppBarMessage(uint message, ref AppBarData data);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr window, out NativeRectangle rectangle);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
}
