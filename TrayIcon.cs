using System;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopClock
{
    public class TrayIcon : IDisposable
    {
        private readonly Settings _s;
        private readonly MainWindow _w;
        private readonly NetworkMonitor _net;
        private readonly UsageStore _usage;
        private readonly NotifyIcon _icon;
        private readonly ContextMenuStrip _menu = new();
        private UsageWindow? _usageWindow;

        public TrayIcon(Settings s, MainWindow w, NetworkMonitor net, UsageStore usage)
        {
            _s = s; _w = w; _net = net; _usage = usage;
            _menu.Opening += (_, _) => Rebuild();
            _icon = new NotifyIcon
            {
                Icon = CreateClockIcon(),
                Text = "Desktop Clock",
                Visible = true,
                ContextMenuStrip = _menu
            };
            _w.RequestMenu += () => { Rebuild(); _menu.Show(Cursor.Position); };

            // Live speed in the tray tooltip (limited to 63 characters by Windows). It is refreshed only while
            // the pointer is over the icon, instead of talking to the shell every second.
            _icon.MouseMove += (_, _) =>
                _icon.Text = $"Down {NetFormat.Speed(_net.DownBytesPerSec, _s.SpeedInBits)}  Up {NetFormat.Speed(_net.UpBytesPerSec, _s.SpeedInBits)}";
            _net.Alert += (title, text) => _icon.ShowBalloonTip(8000, title, text, ToolTipIcon.Warning);
        }

        private void ShowUsage()
        {
            if (_usageWindow != null) { _usageWindow.Activate(); return; }
            _usageWindow = new UsageWindow(_s, _usage);
            _usageWindow.Closed += (_, _) => _usageWindow = null;
            _usageWindow.Show();
        }

        private ToolStripMenuItem NetworkMenu()
        {
            var net = new ToolStripMenuItem("Network meter");
            net.DropDownItems.Add(Item("Show speed labels (download / upload)", () => Change(() => _s.ShowSpeedLabel = !_s.ShowSpeedLabel, refit: true), _s.ShowSpeedLabel));
            net.DropDownItems.Add(Item("Show speed graph (clock background)", () => Change(() => _s.ShowSpeedGraph = !_s.ShowSpeedGraph), _s.ShowSpeedGraph));

            var place = new ToolStripMenuItem("Label position");
            place.DropDownItems.Add(Item("Below the date, centered", () => Change(() => _s.SpeedPlacement = SpeedLabelPlacement.Below, refit: true), _s.SpeedPlacement == SpeedLabelPlacement.Below));
            place.DropDownItems.Add(Item("Beside the date (download left, upload right)", () => Change(() => _s.SpeedPlacement = SpeedLabelPlacement.Beside, refit: true), _s.SpeedPlacement == SpeedLabelPlacement.Beside));
            net.DropDownItems.Add(place);

            var rate = new ToolStripMenuItem("Refresh rate (lower = less CPU)");
            foreach (var (text, secs) in new[] { ("Every second (smoothest)", 1), ("Every 3 seconds", 3), ("Every 5 seconds (lightest)", 5) })
                rate.DropDownItems.Add(Item(text, () => Change(() => _s.UiRefreshSeconds = secs), _s.UiRefreshSeconds == secs));
            net.DropDownItems.Add(rate);

            net.DropDownItems.Add(Item("Speed in bits (Mbps)", () => Change(() => _s.SpeedInBits = !_s.SpeedInBits), _s.SpeedInBits));

            var adapter = new ToolStripMenuItem("Adapter");
            adapter.DropDownItems.Add(Item("All physical adapters", () => PickAdapter(""), string.IsNullOrEmpty(_s.NetworkAdapterId)));
            try
            {
                foreach (var (id, name) in NetworkMonitor.Adapters())
                    adapter.DropDownItems.Add(Item(name, () => PickAdapter(id), _s.NetworkAdapterId == id));
            }
            catch { }
            net.DropDownItems.Add(adapter);

            net.DropDownItems.Add(new ToolStripSeparator());
            net.DropDownItems.Add(Item("Usage report and limits...", ShowUsage));
            return net;
        }

        // A short list of common fonts that are actually installed, plus "More fonts..." for anything else.
        private static readonly string[] CommonFonts =
        {
            "Consolas", "Segoe UI", "Segoe UI Semibold", "Segoe UI Light", "Bahnschrift", "Arial", "Calibri",
            "Cambria", "Courier New", "Georgia", "Lucida Console", "Tahoma", "Trebuchet MS", "Verdana", "Impact"
        };
        private static string[]? _installedCommon;

        private static string[] InstalledCommonFonts()
        {
            if (_installedCommon != null) return _installedCommon;
            var installed = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in System.Windows.Media.Fonts.SystemFontFamilies) installed.Add(f.Source);
            _installedCommon = Array.FindAll(CommonFonts, installed.Contains);
            return _installedCommon;
        }

        private ToolStripMenuItem FontMenu(string title, Func<string> get, Action<string> set)
        {
            var menu = new ToolStripMenuItem(title);
            string current = get();
            var list = InstalledCommonFonts();
            if (Array.IndexOf(list, current) < 0)   // a font chosen through "More fonts..."
                menu.DropDownItems.Add(Item(current, () => { }, true));
            foreach (var name in list)
                menu.DropDownItems.Add(Item(name, () => Change(() => set(name), refit: true),
                    string.Equals(name, current, StringComparison.OrdinalIgnoreCase)));
            menu.DropDownItems.Add(new ToolStripSeparator());
            menu.DropDownItems.Add(Item("More fonts...", () =>
            {
                using var dlg = new FontDialog { ShowEffects = false, AllowScriptChange = false, FontMustExist = true };
                try { dlg.Font = new Font(current, 12f); } catch { }
                if (dlg.ShowDialog() == DialogResult.OK) Change(() => set(dlg.Font.Name), refit: true);
            }));
            return menu;
        }

        private ToolStripMenuItem FontsMenu()
        {
            var fonts = new ToolStripMenuItem("Fonts");
            fonts.DropDownItems.Add(FontMenu("Clock (time) font", () => _s.ClockFont, v => _s.ClockFont = v));
            fonts.DropDownItems.Add(FontMenu("Label font (date and speed labels)", () => _s.LabelFont, v => _s.LabelFont = v));
            return fonts;
        }

        private void PickAdapter(string id)
        {
            _s.NetworkAdapterId = id; _s.Save(); _net.ResetBaseline();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        // Draws a small analog clock face so the tray icon looks like a clock at any DPI.
        private static Icon CreateClockIcon()
        {
            const int size = 64;
            using var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using var face = new SolidBrush(Color.FromArgb(255, 24, 34, 54));
                using var rim = new Pen(Color.FromArgb(255, 0, 229, 255), 5);
                g.FillEllipse(face, 3, 3, size - 6, size - 6);
                g.DrawEllipse(rim, 3, 3, size - 6, size - 6);
                using var hand = new Pen(Color.White, 5) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
                g.DrawLine(hand, 32, 32, 32, 14);   // minute hand
                g.DrawLine(hand, 32, 32, 44, 38);   // hour hand
            }
            IntPtr h = bmp.GetHicon();
            try { return (Icon)Icon.FromHandle(h).Clone(); }
            finally { DestroyIcon(h); }
        }

        private void ToggleShortcut(ShortcutLocation where)
        {
            try { Shortcuts.Set(where, !Shortcuts.Exists(where)); }
            catch (Exception ex)
            {
                MessageBox.Show("Could not change the shortcut: " + ex.Message, "Desktop Clock",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Change(Action a, bool refit = false)
        {
            a(); _s.Save(); _w.ApplyAppearance();
            if (refit) _w.RefitHeight();
        }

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
            _menu.Items.Add(Item("Show seconds", () => Change(() => _s.ShowSeconds = !_s.ShowSeconds, refit: true), _s.ShowSeconds));
            _menu.Items.Add(Item("Show date", () => Change(() => _s.ShowDate = !_s.ShowDate, refit: true), _s.ShowDate));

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

            _menu.Items.Add(FontsMenu());

            var op = new ToolStripMenuItem("Opacity");
            foreach (var pct in new[] { 25, 50, 75, 100 })
                op.DropDownItems.Add(Item(pct + "%", () => Change(() => _s.Opacity = pct / 100.0), Math.Abs(_s.Opacity - pct / 100.0) < 0.01));
            _menu.Items.Add(op);

            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(NetworkMenu());
            _menu.Items.Add(Item("Network usage...", ShowUsage));

            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(Item("Desktop shortcut", () => ToggleShortcut(ShortcutLocation.Desktop), Shortcuts.Exists(ShortcutLocation.Desktop)));
            _menu.Items.Add(Item("Start menu shortcut", () => ToggleShortcut(ShortcutLocation.StartMenu), Shortcuts.Exists(ShortcutLocation.StartMenu)));
            _menu.Items.Add(Item("Start with Windows", () => Autostart.Set(!Autostart.IsEnabled()), Autostart.IsEnabled()));
            _menu.Items.Add(Item("Exit", () => { _s.Save(); System.Windows.Application.Current.Shutdown(); }));
        }

        public void Dispose() { _icon.Visible = false; _icon.Dispose(); _menu.Dispose(); }
    }
}
