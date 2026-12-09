using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace DesktopClock
{
    public partial class UsageWindow : Window
    {
        private readonly Settings _s;
        private readonly UsageStore _usage;
        private readonly DispatcherTimer _refresh = new() { Interval = TimeSpan.FromSeconds(2) };

        public UsageWindow(Settings settings, UsageStore usage)
        {
            InitializeComponent();
            _s = settings; _usage = usage;
            DailyBox.Text = _s.DailyLimitGb.ToString("0.###", CultureInfo.CurrentCulture);
            MonthlyBox.Text = _s.MonthlyLimitGb.ToString("0.###", CultureInfo.CurrentCulture);
            Refresh();
            _refresh.Tick += (_, _) => Refresh();
            _refresh.Start();
            Closed += (_, _) => _refresh.Stop();
        }

        private static string Summary(DayUsage u) =>
            $"Down  {NetFormat.Bytes(u.Down)}\nUp    {NetFormat.Bytes(u.Up)}\nTotal {NetFormat.Bytes(u.Total)}";

        public void Refresh()
        {
            var now = DateTime.Now;
            TodayText.Text = Summary(_usage.Day(now));
            WeekText.Text = Summary(_usage.ThisWeek(now));
            MonthText.Text = Summary(_usage.ThisMonth(now));
            History.ItemsSource = _usage.History(31, now).Select(d => new
            {
                Date = DateTime.ParseExact(d.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("ddd, MMM d, yyyy"),
                Down = NetFormat.Bytes(d.Down),
                Up = NetFormat.Bytes(d.Up),
                Total = NetFormat.Bytes(d.Total)
            }).ToList();
            UpdateLimitStatus(now);
        }

        private void UpdateLimitStatus(DateTime now)
        {
            string text = "Enter 0 for no limit.";
            if (_s.DailyLimitGb > 0 || _s.MonthlyLimitGb > 0)
            {
                var parts = new System.Collections.Generic.List<string>();
                if (_s.DailyLimitGb > 0)
                    parts.Add($"Today: {Percent(_usage.Day(now).Total, _s.DailyLimitGb)} of {_s.DailyLimitGb:0.###} GB");
                if (_s.MonthlyLimitGb > 0)
                    parts.Add($"Month: {Percent(_usage.ThisMonth(now).Total, _s.MonthlyLimitGb)} of {_s.MonthlyLimitGb:0.###} GB");
                text = string.Join("   |   ", parts);
            }
            LimitStatus.Text = text;
        }

        private static string Percent(long used, double limitGb) =>
            (used / (limitGb * 1024 * 1024 * 1024) * 100).ToString("0.#", CultureInfo.CurrentCulture) + "%";

        private static bool TryGb(string text, out double value) =>
            (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) ||
             double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            && value >= 0 && !double.IsInfinity(value);

        private void SaveLimits_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGb(DailyBox.Text, out double daily) || !TryGb(MonthlyBox.Text, out double monthly))
            {
                MessageBox.Show(this, "Enter a number of gigabytes (0 or more) in both boxes.", "Network usage",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _s.DailyLimitGb = daily; _s.MonthlyLimitGb = monthly; _s.Save();
            UpdateLimitStatus(DateTime.Now);
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, "Delete all recorded network usage history? This cannot be undone.",
                    "Reset history", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes)
            {
                _usage.Clear();
                Refresh();
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
