using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Windows.Forms.Integration;

namespace Yearbar;

internal sealed class TrayIcon : IDisposable
{
    private readonly Icon _image;
    private readonly ContextMenuStrip _menu;
    private readonly NotifyIcon _icon;

    public TrayIcon(MainWindow window, Action exit)
    {
        WindowsFormsHost.EnableWindowsFormsInterop();
        var resource = App.GetResourceStream(new Uri("Assets/Yearbar.ico", UriKind.Relative))
            ?? throw new InvalidOperationException("The Yearbar icon resource is missing.");
        using (var stream = resource.Stream)
            _image = new Icon(stream, SystemInformation.SmallIconSize);

        var show = new ToolStripMenuItem("&Show Yearbar", null, (_, _) => window.ShowWidget());
        var hide = new ToolStripMenuItem("&Hide Yearbar", null, (_, _) => window.Hide());
        var precision = new ToolStripMenuItem("&Decimal places");
        for (int places = 0; places <= PrecisionSettings.Maximum; places++)
        {
            int value = places;
            var option = new ToolStripMenuItem(value.ToString(CultureInfo.CurrentCulture), null,
                (_, _) => window.SetPrecision(value));
            precision.DropDownItems.Add(option);
        }

        _menu = new ContextMenuStrip { RenderMode = ToolStripRenderMode.System };
        _menu.Items.AddRange([show, hide, new ToolStripSeparator(), precision, new ToolStripSeparator(),
            new ToolStripMenuItem("E&xit", null, (_, _) => exit())]);
        _menu.Opening += (_, _) =>
        {
            hide.Enabled = window.IsVisible;
            for (int places = 0; places < precision.DropDownItems.Count; places++)
                ((ToolStripMenuItem)precision.DropDownItems[places]).Checked = places == window.Precision;
        };

        _icon = new NotifyIcon { Icon = _image, Text = "Yearbar", ContextMenuStrip = _menu, Visible = true };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                window.ShowWidget();
        };
    }

    public void Dispose()
    {
        _icon.Dispose();
        _menu.Dispose();
        _image.Dispose();
    }
}
