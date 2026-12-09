using System;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopClock
{
    public class TrayIcon : IDisposable
    {
        private readonly Settings _s;
        private readonly MainWindow _w;
        private readonly NotifyIcon _icon;
        private readonly ContextMenuStrip _menu = new();

        public TrayIcon(Settings s, MainWindow w)
        {
            _s = s; _w = w;
            _menu.Opening += (_, _) => Rebuild();
            _icon = new NotifyIcon
            {
                Icon = SystemIcons.Information,
                Text = "Desktop Clock",
                Visible = true,
                ContextMenuStrip = _menu
            };
            _w.RequestMenu += () => { Rebuild(); _menu.Show(Cursor.Position); };
        }

        private void Change(Action a) { a(); _s.Save(); _w.ApplyAppearance(); }

        private ToolStripMenuItem Item(string text, Action onClick, bool check = false)
        {
            var i = new ToolStripMenuItem(text) { Checked = check };
            i.Click += (_, _) => onClick();
            return i;
        }

        private void Rebuild()
        {
            _menu.Items.Clear();
            _menu.Items.Add(Item(_s.Locked ? "Unlock position" : "Lock position", () => Change(() => _s.Locked = !_s.Locked)));
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(Item("24-hour format", () => Change(() => _s.Use24Hour = !_s.Use24Hour), _s.Use24Hour));
            _menu.Items.Add(Item("Show seconds", () => Change(() => _s.ShowSeconds = !_s.ShowSeconds), _s.ShowSeconds));
            _menu.Items.Add(Item("Show date", () => Change(() => _s.ShowDate = !_s.ShowDate), _s.ShowDate));

            var size = new ToolStripMenuItem("Size (or drag corner / mouse wheel)");
            foreach (var (name, v) in new[] { ("Small", 180.0), ("Medium", 300.0), ("Large", 450.0), ("Extra large", 700.0) })
                size.DropDownItems.Add(Item(name, () => Change(() => _w.SetScale(v)), Math.Abs(_s.Width - v) < 5));
            _menu.Items.Add(size);

            var color = new ToolStripMenuItem("Color");
            foreach (var (name, hex) in new[] { ("White", "#FFFFFF"), ("Green", "#39FF14"), ("Cyan", "#00E5FF"),
                                                ("Yellow", "#FFEB3B"), ("Orange", "#FF9800"), ("Red", "#FF3B30") })
                color.DropDownItems.Add(Item(name, () => Change(() => _s.ColorHex = hex),
                    string.Equals(_s.ColorHex, hex, StringComparison.OrdinalIgnoreCase)));
            color.DropDownItems.Add(Item("Custom...", () =>
            {
                using var dlg = new ColorDialog { FullOpen = true };
                if (dlg.ShowDialog() == DialogResult.OK)
                    Change(() => _s.ColorHex = $"#{dlg.Color.R:X2}{dlg.Color.G:X2}{dlg.Color.B:X2}");
            }));
            _menu.Items.Add(color);

            var op = new ToolStripMenuItem("Opacity");
            foreach (var pct in new[] { 25, 50, 75, 100 })
                op.DropDownItems.Add(Item(pct + "%", () => Change(() => _s.Opacity = pct / 100.0), Math.Abs(_s.Opacity - pct / 100.0) < 0.01));
            _menu.Items.Add(op);

            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(Item("Start with Windows", () => Autostart.Set(!Autostart.IsEnabled()), Autostart.IsEnabled()));
            _menu.Items.Add(Item("Exit", () => { _s.Save(); System.Windows.Application.Current.Shutdown(); }));
        }

        public void Dispose() { _icon.Visible = false; _icon.Dispose(); _menu.Dispose(); }
    }
}
