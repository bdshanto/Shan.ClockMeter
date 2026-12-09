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
        private readonly NetworkMonitor? _net;
        public event Action? RequestMenu;

        // The clock timer is re-armed after every tick to fire exactly on the next second (or minute when
        // seconds are hidden), so an idle clock wakes up once per second, or once per minute, and no more.
        private readonly DispatcherTimer _clockTimer = new();
        private readonly DispatcherTimer _topTimer = new() { Interval = TimeSpan.FromSeconds(15) };
        private NativeMethods.ForegroundWatcher? _watcher;
        private string _lastTime = "";
        private int _lastDateKey = -1;
        private string _appliedClockFont = "", _appliedLabelFont = "";

        // Last 60 speed samples in a fixed ring buffer (no per-second allocations).
        private const int GraphPoints = 60;
        private readonly double[] _downHistory = new double[GraphPoints];
        private readonly double[] _upHistory = new double[GraphPoints];
        private int _head, _count;
        private int _sinceRepaint;
        private double _sumDown, _sumUp;

        public MainWindow(Settings settings, NetworkMonitor? net = null)
        {
            _s = settings;
            _net = net;
            InitializeComponent();

            Width = Math.Max(120, _s.Width); Height = Math.Max(40, _s.Height);
            WindowStartupLocation = WindowStartupLocation.Manual;
            if (!double.IsNaN(_s.Left) && !double.IsNaN(_s.Top))
            {
                Left = _s.Left; Top = _s.Top;
            }
            else
            {
                Left = SystemParameters.WorkArea.Right - 300;
                Top = SystemParameters.WorkArea.Top + 20;
            }

            _clockTimer.Tick += (_, _) => { UpdateText(); ArmClockTimer(); };
            ArmClockTimer();
            _clockTimer.Start();

            // Re-assert "always on top" when another window takes the foreground, plus a slow safety net.
            _topTimer.Tick += (_, _) => ForceTopmost();
            _topTimer.Start();

            Loaded += (_, _) => { ApplyAppearance(); RefitHeight(); ClampToScreen(); };
            SourceInitialized += (_, _) => _watcher = new NativeMethods.ForegroundWatcher(ForceTopmost);
            Closed += (_, _) => { _watcher?.Dispose(); _clockTimer.Stop(); _topTimer.Stop(); };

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

            Graph.SizeChanged += (_, _) => { Graph.Clip = new RectangleGeometry(new Rect(0, 0, Graph.ActualWidth, Graph.ActualHeight), 7, 7); DrawGraph(); };
            if (_net != null) _net.Updated += UpdateNet;
        }

        // ---- time ----

        private void ArmClockTimer()
        {
            var now = DateTime.Now;
            long unit = _s.ShowSeconds ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute;
            double ms = (unit - now.Ticks % unit) / (double)TimeSpan.TicksPerMillisecond + 5;
            _clockTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(20, ms));
        }

        private void UpdateText(bool force = false)
        {
            var now = DateTime.Now;
            string fmt = _s.Use24Hour
                ? (_s.ShowSeconds ? "HH:mm:ss" : "HH:mm")
                : (_s.ShowSeconds ? "hh:mm:ss tt" : "hh:mm tt");
            string time = now.ToString(fmt);
            if (force || time != _lastTime) { TimeText.Text = time; _lastTime = time; }

            int dateKey = now.Year * 1000 + now.DayOfYear;
            if (_s.ShowDate && (force || dateKey != _lastDateKey))
            {
                DateText.Text = now.ToString("dddd, MMM d, yyyy");
                _lastDateKey = dateKey;
            }
        }

        // ---- network meter ----

        private void UpdateNet()
        {
            if (_net == null) return;
            bool label = _s.ShowSpeedLabel, graph = _s.ShowSpeedGraph;
            if (!label && !graph) return;   // nothing to draw: do no work

            double down = _net.DownBytesPerSec, up = _net.UpBytesPerSec;
            if (graph)
            {
                _downHistory[_head] = down; _upHistory[_head] = up;
                _head = (_head + 1) % GraphPoints;
                if (_count < GraphPoints) _count++;
            }

            // Every repaint of a window costs CPU, so repaint every N seconds (N = refresh rate) and
            // show the average over that period. Sampling and usage totals stay at one-second accuracy.
            _sumDown += down; _sumUp += up;
            int every = Math.Clamp(_s.UiRefreshSeconds, 1, 10);
            if (++_sinceRepaint < every) return;
            double avgDown = _sumDown / _sinceRepaint, avgUp = _sumUp / _sinceRepaint;
            _sinceRepaint = 0; _sumDown = _sumUp = 0;

            if (label) UpdateLabels(avgDown, avgUp);
            if (graph) DrawGraph();
        }

        private void UpdateLabels(double down, double up)
        {
            string d = "↓ " + NetFormat.Speed(down, _s.SpeedInBits);
            string u = "↑ " + NetFormat.Speed(up, _s.SpeedInBits);
            bool beside = _s.SpeedPlacement == SpeedLabelPlacement.Beside;
            bool first = (beside ? DownSide.Text : DownRun.Text).Length == 0;   // labels were empty until now
            if (beside) { DownSide.Text = d; UpSide.Text = u; }
            else { DownRun.Text = d; UpRun.Text = u; }
            if (first) RefitHeight();   // the real label text changes the content's size, so fit the height once
        }

        // The graph is the clock's background: it fills the whole window, and both lines
        // share one scale (at least 10 KB/s) so upload and download can be compared.
        private void DrawGraph()
        {
            if (!_s.ShowSpeedGraph || _count == 0) return;
            double w = Graph.ActualWidth, h = Graph.ActualHeight;
            if (w < 2 || h < 2) return;

            double max = 10 * 1024;
            for (int i = 0; i < _count; i++) max = Math.Max(max, Math.Max(_downHistory[i], _upHistory[i]));

            double top = h * 0.12, usable = h - top - 2;   // headroom so peaks do not touch the edge
            double step = w / (GraphPoints - 1);
            int start = (_head - _count + GraphPoints) % GraphPoints;

            var downLine = new PointCollection(_count); var upLine = new PointCollection(_count);
            var downArea = new PointCollection(_count + 2); var upArea = new PointCollection(_count + 2);
            double firstX = 0, lastX = 0;
            for (int i = 0; i < _count; i++)
            {
                int k = (start + i) % GraphPoints;
                double x = w - (_count - 1 - i) * step;
                if (i == 0) { firstX = x; downArea.Add(new Point(x, h)); upArea.Add(new Point(x, h)); }
                var dp = new Point(x, top + usable - _downHistory[k] / max * usable);
                var up = new Point(x, top + usable - _upHistory[k] / max * usable);
                downLine.Add(dp); upLine.Add(up); downArea.Add(dp); upArea.Add(up);
                lastX = x;
            }
            downArea.Add(new Point(lastX, h)); upArea.Add(new Point(lastX, h));

            // An idle connection draws the same flat line again and again: leave the screen alone then.
            if (SamePoints(DownLine.Points, downLine) && SamePoints(UpLine.Points, upLine)) return;
            DownLine.Points = downLine; UpLine.Points = upLine;
            DownFill.Points = downArea; UpFill.Points = upArea;
        }

        private static bool SamePoints(PointCollection a, PointCollection b)
        {
            if (a == null || a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (Math.Abs(a[i].X - b[i].X) > 0.25 || Math.Abs(a[i].Y - b[i].Y) > 0.25) return false;
            return true;
        }

        // ---- layout and appearance ----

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

            if (_s.ClockFont != _appliedClockFont)
            {
                TimeText.FontFamily = new FontFamily(_s.ClockFont);
                _appliedClockFont = _s.ClockFont;
            }
            if (_s.LabelFont != _appliedLabelFont)
            {
                var f = new FontFamily(_s.LabelFont);
                DateText.FontFamily = f; DownSide.FontFamily = f; UpSide.FontFamily = f; DownRun.FontFamily = f; UpRun.FontFamily = f;
                _appliedLabelFont = _s.LabelFont;
            }

            // Each part can be shown on its own: date, speed labels, and graph.
            bool labels = _s.ShowSpeedLabel;
            bool beside = _s.SpeedPlacement == SpeedLabelPlacement.Beside;
            DateText.Visibility = _s.ShowDate ? Visibility.Visible : Visibility.Collapsed;
            DownChip.Visibility = UpChip.Visibility = labels && beside ? Visibility.Visible : Visibility.Collapsed;
            NetText.Visibility = labels && !beside ? Visibility.Visible : Visibility.Collapsed;
            InfoRow.Visibility = _s.ShowDate || (labels && beside) ? Visibility.Visible : Visibility.Collapsed;
            Graph.Visibility = _s.ShowSpeedGraph ? Visibility.Visible : Visibility.Collapsed;

            Opacity = _s.Opacity;
            ResizeMode = _s.Locked ? ResizeMode.NoResize : ResizeMode.CanResizeWithGrip;
            Frame.BorderBrush = _s.Locked ? Brushes.Transparent : new SolidColorBrush(Color.FromArgb(160, 255, 255, 255));
            Frame.Background = new SolidColorBrush(Color.FromArgb(_s.Locked ? (byte)1 : (byte)60, 0, 0, 0));
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero) NativeMethods.ApplyStyles(hwnd, _s.Locked);

            UpdateText(force: true);
            if (_net != null && labels) UpdateLabels(_net.DownBytesPerSec, _net.UpBytesPerSec);
            ArmClockTimer();   // seconds may have just been switched on or off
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
