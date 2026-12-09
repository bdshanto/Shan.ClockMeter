using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace DesktopClock
{
    public partial class MainWindow : Window
    {
        private readonly Settings _s;
        private readonly DispatcherTimer _timer;
        public event Action? RequestMenu;

        private readonly NetworkMonitor? _net;
        private const int GraphPoints = 60;
        private readonly System.Collections.Generic.Queue<double> _downHistory = new();
        private readonly System.Collections.Generic.Queue<double> _upHistory = new();

        public MainWindow(Settings settings, NetworkMonitor? net = null)
        {
            _s = settings;
            _net = net;
            InitializeComponent();

            Width = Math.Max(120, _s.Width); Height = Math.Max(40, _s.Height);
            if (!double.IsNaN(_s.Left) && !double.IsNaN(_s.Top))
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = _s.Left; Top = _s.Top;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = SystemParameters.WorkArea.Right - 300;
                Top = SystemParameters.WorkArea.Top + 20;
            }

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _timer.Tick += (_, _) => { UpdateText(); ForceTopmost(); };
            _timer.Start();

            Loaded += (_, _) => { ApplyAppearance(); RefitHeight(); ClampToScreen(); };
            LocationChanged += (_, _) => { _s.Left = Left; _s.Top = Top; };
            SizeChanged += (_, _) => { _s.Width = ActualWidth; _s.Height = ActualHeight; };
            MouseWheel += (_, e) => { if (_s.Locked) return; double f = e.Delta > 0 ? 1.1 : 1 / 1.1; Width = Math.Max(120, Width * f); Height = Math.Max(40, Height * f); _s.Save(); };
            MouseLeftButtonUp += (_, _) => _s.Save();
            MouseLeftButtonDown += (_, e) =>
            {
                if (_s.Locked) return;
                try { DragMove(); } catch { }
                _s.Left = Left; _s.Top = Top; _s.Save();
            };
            MouseRightButtonUp += (_, _) => { if (!_s.Locked) RequestMenu?.Invoke(); };
            Closing += (_, _) => _s.Save();

            Graph.SizeChanged += (_, _) => DrawGraph();
            if (_net != null) _net.Updated += UpdateNet;
        }

        private void UpdateNet()
        {
            if (_net == null) return;
            double down = _net.DownBytesPerSec, up = _net.UpBytesPerSec;
            DownRun.Text = "↓ " + NetFormat.Speed(down, _s.SpeedInBits);
            UpRun.Text = "↑ " + NetFormat.Speed(up, _s.SpeedInBits);

            _downHistory.Enqueue(down); _upHistory.Enqueue(up);
            while (_downHistory.Count > GraphPoints) { _downHistory.Dequeue(); _upHistory.Dequeue(); }
            DrawGraph();
        }

        // The graph is the clock's background: it fills the whole window, and both lines
        // share one scale (at least 10 KB/s) so upload and download can be compared.
        private void DrawGraph()
        {
            double w = Graph.ActualWidth, h = Graph.ActualHeight;
            if (w < 2 || h < 2) return;
            Graph.Clip = new RectangleGeometry(new Rect(0, 0, w, h), 7, 7);

            double max = 10 * 1024;
            foreach (var v in _downHistory) max = Math.Max(max, v);
            foreach (var v in _upHistory) max = Math.Max(max, v);

            var d = _downHistory.ToArray(); var u = _upHistory.ToArray();
            int n = d.Length;
            double top = h * 0.12, usable = h - top - 2;   // headroom so peaks do not touch the edge
            double step = w / (GraphPoints - 1);

            var downLine = new PointCollection(); var upLine = new PointCollection();
            for (int i = 0; i < n; i++)
            {
                double x = w - (n - 1 - i) * step;
                downLine.Add(new Point(x, top + usable - d[i] / max * usable));
                upLine.Add(new Point(x, top + usable - u[i] / max * usable));
            }
            DownLine.Points = downLine; UpLine.Points = upLine;
            DownFill.Points = Area(downLine, h); UpFill.Points = Area(upLine, h);
        }

        // Close a line into a filled shape that sits on the bottom edge.
        private static PointCollection Area(PointCollection line, double height)
        {
            var area = new PointCollection();
            if (line.Count == 0) return area;
            area.Add(new Point(line[0].X, height));
            foreach (var p in line) area.Add(p);
            area.Add(new Point(line[line.Count - 1].X, height));
            return area;
        }

        // Keep the window's aspect ratio matching its content after rows are shown or hidden.
        public void RefitHeight()
        {
            if (ClockView.Child is not FrameworkElement el) return;
            UpdateLayout();   // apply pending text changes first, or the measurement below can be stale
            el.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var d = el.DesiredSize;
            if (d.Width <= 0) return;
            var m = ClockView.Margin;
            double innerW = Math.Max(1, Width - m.Left - m.Right - 2);
            Height = Math.Max(40, innerW * d.Height / d.Width + m.Top + m.Bottom + 2);
        }

        public void ApplyAppearance()
        {
            Color c;
            try { c = (Color)ColorConverter.ConvertFromString(_s.ColorHex); }
            catch { c = Colors.White; }
            var brush = new SolidColorBrush(c);
            TimeText.Foreground = brush; DateText.Foreground = brush;
            DateText.Visibility = _s.ShowDate ? Visibility.Visible : Visibility.Collapsed;
            NetPanel.Visibility = _s.ShowNetwork ? Visibility.Visible : Visibility.Collapsed;
            Graph.Visibility = _s.ShowNetwork ? Visibility.Visible : Visibility.Collapsed;
            Opacity = _s.Opacity;
            ResizeMode = _s.Locked ? ResizeMode.NoResize : ResizeMode.CanResizeWithGrip;
            Frame.BorderBrush = _s.Locked ? Brushes.Transparent : new SolidColorBrush(Color.FromArgb(160, 255, 255, 255));
            Frame.Background = new SolidColorBrush(Color.FromArgb(_s.Locked ? (byte)1 : (byte)60, 0, 0, 0));
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero) NativeMethods.ApplyStyles(hwnd, _s.Locked);
            UpdateText();
        }

        public void SetScale(double width)
        {
            double ratio = ActualHeight > 0 && ActualWidth > 0 ? ActualHeight / ActualWidth : 110.0 / 300.0;
            Width = width; Height = width * ratio;
        }

        private void ForceTopmost()
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero) NativeMethods.BringToTop(hwnd);
        }

        private void UpdateText()
        {
            var now = DateTime.Now;
            string fmt = _s.Use24Hour
                ? (_s.ShowSeconds ? "HH:mm:ss" : "HH:mm")
                : (_s.ShowSeconds ? "hh:mm:ss tt" : "hh:mm tt");
            TimeText.Text = now.ToString(fmt);
            DateText.Text = now.ToString("dddd, MMM d, yyyy");
        }

        private void ClampToScreen()
        {
            double maxL = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 40;
            double maxT = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 40;
            if (Left > maxL || Left + ActualWidth < SystemParameters.VirtualScreenLeft + 40)
                Left = SystemParameters.WorkArea.Right - ActualWidth - 20;
            if (Top > maxT || Top < SystemParameters.VirtualScreenTop)
                Top = SystemParameters.WorkArea.Top + 20;
        }
    }
}
