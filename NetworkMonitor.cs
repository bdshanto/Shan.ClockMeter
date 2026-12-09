using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Windows.Threading;

namespace DesktopClock
{
    // Samples network adapter counters once a second, publishes current speed and records daily totals.
    public sealed class NetworkMonitor : IDisposable
    {
        private readonly Settings _s;
        private readonly UsageStore _usage;
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private Dictionary<string, (long rx, long tx)> _last = new();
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
        }

        public void Start() { Snapshot(); _timer.Start(); }

        public void Dispose() { _timer.Stop(); _usage.Save(); }

        // Forget the previous counters, e.g. after the user picks another adapter.
        public void ResetBaseline() { _last = Read(); _lastAt = _clock.Elapsed; }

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

        // Current byte counters for the selected adapter, or all physical adapters that are up.
        private Dictionary<string, (long rx, long tx)> Read()
        {
            var result = new Dictionary<string, (long, long)>();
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

                    var st = ni.GetIPStatistics();
                    result[ni.Id] = (st.BytesReceived, st.BytesSent);
                }
                catch { /* adapter disappeared while reading */ }
            }
            return result;
        }

        private void Snapshot() { _last = Read(); _lastAt = _clock.Elapsed; }

        private void Tick()
        {
            var now = Read();
            var at = _clock.Elapsed;
            double seconds = Math.Max(0.001, (at - _lastAt).TotalSeconds);

            long down = 0, up = 0;
            foreach (var (id, cur) in now)
            {
                // A new adapter or a reset counter contributes nothing for this sample.
                if (!_last.TryGetValue(id, out var prev)) continue;
                if (cur.rx >= prev.rx) down += cur.rx - prev.rx;
                if (cur.tx >= prev.tx) up += cur.tx - prev.tx;
            }
            _last = now; _lastAt = at;

            DownBytesPerSec = down / seconds;
            UpBytesPerSec = up / seconds;
            _usage.Add(DateTime.Now, down, up);
            CheckLimits();

            if (++_ticksSinceSave >= 30) { _ticksSinceSave = 0; _usage.Save(); }
            Updated?.Invoke();
        }

        private void CheckLimits()
        {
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
