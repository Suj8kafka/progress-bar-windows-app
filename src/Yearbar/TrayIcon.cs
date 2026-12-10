using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Forms.Integration;

namespace Yearbar;

internal sealed class TrayIcon : IDisposable
{
    private Icon _image;
    private int _displayedPercent;
    private readonly ContextMenuStrip _menu;
    private readonly NotifyIcon _icon;

    public TrayIcon(MainWindow window, Action preferences, Action about, Action exit)
    {
        WindowsFormsHost.EnableWindowsFormsInterop();
        _image = DrawProgress(0);

        var visibility = new ToolStripMenuItem("&Show Widget", null, (_, _) =>
        {
            if (window.IsWidgetShown)
                window.HideWidget();
            else
                window.ShowWidget();
        });
        var reset = new ToolStripMenuItem("&Reset Position", null, (_, _) =>
        {
            window.ResetPosition();
            window.ShowWidget();
        });

        _menu = new ContextMenuStrip { RenderMode = ToolStripRenderMode.System };
        _menu.Items.AddRange([visibility, new ToolStripMenuItem("&Preferences…", null, (_, _) => preferences()), reset,
            new ToolStripSeparator(), new ToolStripMenuItem("&About", null, (_, _) => about()),
            new ToolStripMenuItem("E&xit", null, (_, _) => exit())]);
        _menu.Opening += (_, _) => visibility.Text = window.IsWidgetShown ? "&Hide Widget" : "&Show Widget";

        _icon = new NotifyIcon { Icon = _image, Text = App.DisplayName, ContextMenuStrip = _menu, Visible = true };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                window.ShowWidget();
        };
    }

    public void Update(double yearFraction, string tooltip)
    {
        if (_icon.Text != tooltip)
            _icon.Text = tooltip;

        var size = SystemInformation.SmallIconSize;
        int percent = (int)Math.Round(Math.Clamp(yearFraction, 0, 1) * 100);
        if (_displayedPercent == percent && _image.Size == size)
            return;

        Icon replacement = DrawProgress(percent);
        _icon.Icon = replacement;
        _image.Dispose();
        _image = replacement;
        _displayedPercent = percent;
    }

    public void Dispose()
    {
        _icon.Dispose();
        _menu.Dispose();
        _image.Dispose();
    }

    private static Icon DrawProgress(int percent)
    {
        Size size = SystemInformation.SmallIconSize;
        using var bitmap = new Bitmap(size.Width, size.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.ScaleTransform(size.Width / 16f, size.Height / 16f);

        var ring = new RectangleF(2.5f, 2.5f, 11, 11);
        using var outline = new Pen(Color.FromArgb(25, 28, 32), 5);
        using var track = new Pen(Color.FromArgb(142, 148, 156), 2.8f);
        using var progress = new Pen(Color.White, 2.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        graphics.DrawEllipse(outline, ring);
        graphics.DrawEllipse(track, ring);
        if (percent >= 100)
            graphics.DrawEllipse(progress, ring);
        else if (percent > 0)
            graphics.DrawArc(progress, ring, -90, percent * 3.6f);

        nint handle = bitmap.GetHicon();
        try
        {
            using var borrowedIcon = Icon.FromHandle(handle);
            return (Icon)borrowedIcon.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint icon);
}
