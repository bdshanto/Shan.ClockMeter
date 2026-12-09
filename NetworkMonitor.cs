using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Windows.Threading;

namespace DesktopClock
{
    // Samples network adapter counters once a second, publishes current speed and records daily totals.
    // The adapter list is cached (rebuilt only when Windows reports a network change), so a normal tick
    // just reads a few counters and allocates almost nothing.
    public sealed class NetworkMonitor : IDisposable
    {
        private readonly Settings _s;
        private readonly UsageStore _usage;
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        private readonly List<(string Id, NetworkInterface Ni)> _ifaces = new();
        private volatile bool _ifacesDirty = true;
        private TimeSpan _ifacesAt;

        // Two buffers that swap each tick, so no dictionary is allocated per sample.
        private Dictionary<string, (long rx, long tx)> _last = new();
        private Dictionary<string, (long rx, long tx)> _cur = new();
        private TimeSpan _lastAt;
        private int _ticksSinceSave;

        public double DownBytesPerSec { get; private set; }
        public double UpBytesPerSec { get; private set; }

        public event Action? Updated;
        public event Action<string, string>? Alert;   // title, message

        public NetworkMonitor(Settings settings, UsageStore usage)
        {
            _s = settings; _usage = usage;
            _timer.Tick += (_, _) => Tick();
            NetworkChange.NetworkAddressChanged += OnNetworkChanged;
            NetworkChange.NetworkAvailabilityChanged += OnNetworkChanged;
        }

        private void OnNetworkChanged(object? sender, EventArgs e) => _ifacesDirty = true;

        public void Start() { Snapshot(); ArmTimer(); _timer.Start(); }

        // Fire on the next whole second, just like the clock, so the time and the speed readout change
        // in the same repaint instead of causing two repaints per second.
        private void ArmTimer()
        {
            long ticks = DateTime.Now.Ticks % TimeSpan.TicksPerSecond;
            double ms = (TimeSpan.TicksPerSecond - ticks) / (double)TimeSpan.TicksPerMillisecond + 5;
            _timer.Interval = TimeSpan.FromMilliseconds(Math.Max(20, ms));
        }

        public void Dispose()
        {
            _timer.Stop();
            NetworkChange.NetworkAddressChanged -= OnNetworkChanged;
            NetworkChange.NetworkAvailabilityChanged -= OnNetworkChanged;
            _usage.Save();
        }

        // Forget the previous counters, e.g. after the user picks another adapter.
        public void ResetBaseline() { _ifacesDirty = true; Snapshot(); }

        public static List<(string Id, string Name)> Adapters()
        {
            var list = new List<(string, string)>();
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                    ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                list.Add((ni.Id, ni.Name + " - " + ni.Description));
            }
            return list;
        }

        private static bool IsVirtual(NetworkInterface ni)
        {
            string d = ni.Description;
            return d.Contains("Virtual", StringComparison.OrdinalIgnoreCase)
                || d.Contains("vEthernet", StringComparison.OrdinalIgnoreCase)
                || d.Contains("VMware", StringComparison.OrdinalIgnoreCase)
                || d.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase)
                || d.Contains("Pseudo", StringComparison.OrdinalIgnoreCase)
                || d.Contains("Loopback", StringComparison.OrdinalIgnoreCase);
        }

        // Rebuild the list of adapters to watch: the selected one, or all physical adapters that are up.
        private void RefreshInterfaces()
        {
            _ifaces.Clear();
            bool all = string.IsNullOrEmpty(_s.NetworkAdapterId);
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                try
                {
                    if (all)
                    {
                        if (ni.OperationalStatus != OperationalStatus.Up) continue;
                        if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                            ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                        if (IsVirtual(ni)) continue;
                    }
                    else if (ni.Id != _s.NetworkAdapterId) continue;
                    _ifaces.Add((ni.Id, ni));
                }
                catch { /* adapter disappeared while reading */ }
            }
            _ifacesDirty = false;
            _ifacesAt = _clock.Elapsed;
        }

        // Current byte counters of the watched adapters, written into 'into'.
        private void Read(Dictionary<string, (long rx, long tx)> into)
        {
            into.Clear();
            // Rebuild on a network change, and as a safety net once a minute.
            if (_ifacesDirty || (_clock.Elapsed - _ifacesAt).TotalSeconds > 60) RefreshInterfaces();
            foreach (var (id, ni) in _ifaces)
            {
                try
                {
                    var st = ni.GetIPStatistics();
                    into[id] = (st.BytesReceived, st.BytesSent);
                }
                catch { _ifacesDirty = true; }   // adapter went away; rebuild next tick
            }
        }

        private void Snapshot()
        {
            Read(_last);
            _lastAt = _clock.Elapsed;
        }

        private void Tick()
        {
            Read(_cur);
            var at = _clock.Elapsed;
            double seconds = Math.Max(0.001, (at - _lastAt).TotalSeconds);

            long down = 0, up = 0;
            foreach (var (id, cur) in _cur)
            {
                // A new adapter or a reset counter contributes nothing for this sample.
                if (!_last.TryGetValue(id, out var prev)) continue;
                if (cur.rx >= prev.rx) down += cur.rx - prev.rx;
                if (cur.tx >= prev.tx) up += cur.tx - prev.tx;
            }
            (_last, _cur) = (_cur, _last);
            _lastAt = at;

            DownBytesPerSec = down / seconds;
            UpBytesPerSec = up / seconds;
            _usage.Add(DateTime.Now, down, up);
            CheckLimits();

            if (++_ticksSinceSave >= 30) { _ticksSinceSave = 0; _usage.Save(); }
            Updated?.Invoke();
            ArmTimer();
        }

        private void CheckLimits()
        {
            if (_s.DailyLimitGb <= 0 && _s.MonthlyLimitGb <= 0) return;   // nothing to check: skip the work
            var now = DateTime.Now;
            Check(_s.DailyLimitGb, _usage.Day(now).Total, "d" + now.ToString("yyyyMMdd"), "daily");
            Check(_s.MonthlyLimitGb, _usage.ThisMonth(now).Total, "m" + now.ToString("yyyyMM"), "monthly");
        }

        private void Check(double limitGb, long used, string keyBase, string label)
        {
            if (limitGb <= 0) return;
            double limit = limitGb * 1024 * 1024 * 1024;
            if (used >= limit && _usage.TryMarkAlert(keyBase + "-100"))
                Alert?.Invoke("Data limit reached",
                    $"You have used {NetFormat.Bytes(used)}, reaching your {label} limit of {limitGb:0.###} GB.");
            else if (used >= limit * 0.8 && used < limit && _usage.TryMarkAlert(keyBase + "-80"))
                Alert?.Invoke("Approaching data limit",
                    $"You have used {NetFormat.Bytes(used)} of your {label} limit of {limitGb:0.###} GB (80%).");
        }
    }
}
