using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace DesktopClock
{
    public class DayUsage
    {
        public string Date { get; set; } = "";   // yyyy-MM-dd
        public long Down { get; set; }
        public long Up { get; set; }
        public long Total => Down + Up;
    }

    // Persists per-day network totals to %AppData%\DesktopClock\usage.json.
    public sealed class UsageStore
    {
        private class Data
        {
            public List<DayUsage> Days { get; set; } = new();
            public List<string> Alerts { get; set; } = new();
        }

        private const int KeepDays = 400;
        private readonly string _path;
        private readonly Dictionary<string, DayUsage> _days = new();
        private readonly HashSet<string> _alerts = new();
        private bool _dirty;

        public UsageStore(string? path = null)
        {
            _path = path ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "DesktopClock", "usage.json");
        }

        private static string Key(DateTime day) => day.ToString("yyyy-MM-dd");

        public static UsageStore Load(string? path = null)
        {
            var store = new UsageStore(path);
            try
            {
                if (File.Exists(store._path))
                {
                    var data = JsonSerializer.Deserialize<Data>(File.ReadAllText(store._path));
                    if (data != null)
                    {
                        foreach (var d in data.Days) store._days[d.Date] = d;
                        foreach (var a in data.Alerts) store._alerts.Add(a);
                    }
                }
            }
            catch { }
            return store;
        }

        public void Save()
        {
            if (!_dirty) return;
            try
            {
                string cutoff = Key(DateTime.Today.AddDays(-KeepDays));
                var days = _days.Values.Where(d => string.CompareOrdinal(d.Date, cutoff) >= 0)
                                       .OrderBy(d => d.Date).ToList();
                var alerts = _alerts.Where(a => a.Length > 1).ToList();
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.WriteAllText(_path, JsonSerializer.Serialize(new Data { Days = days, Alerts = alerts },
                    new JsonSerializerOptions { WriteIndented = true }));
                _dirty = false;
            }
            catch { }
        }

        public void Add(DateTime day, long down, long up)
        {
            if (down <= 0 && up <= 0) return;
            string k = Key(day);
            if (!_days.TryGetValue(k, out var d)) _days[k] = d = new DayUsage { Date = k };
            d.Down += Math.Max(0, down);
            d.Up += Math.Max(0, up);
            _dirty = true;
        }

        public DayUsage Day(DateTime day) =>
            _days.TryGetValue(Key(day), out var d) ? d : new DayUsage { Date = Key(day) };

        // Sum of the inclusive date range.
        public DayUsage Range(DateTime from, DateTime to)
        {
            string a = Key(from), b = Key(to);
            var sum = new DayUsage { Date = a + ".." + b };
            foreach (var d in _days.Values)
                if (string.CompareOrdinal(d.Date, a) >= 0 && string.CompareOrdinal(d.Date, b) <= 0)
                { sum.Down += d.Down; sum.Up += d.Up; }
            return sum;
        }

        public DayUsage ThisMonth(DateTime now) => Range(new DateTime(now.Year, now.Month, 1), now.Date);

        // Monday-based calendar week.
        public DayUsage ThisWeek(DateTime now)
        {
            int back = ((int)now.DayOfWeek + 6) % 7;
            return Range(now.Date.AddDays(-back), now.Date);
        }

        // Most recent days first, including days with no traffic so the table has no gaps.
        public List<DayUsage> History(int days, DateTime now) =>
            Enumerable.Range(0, days).Select(i => Day(now.Date.AddDays(-i))).ToList();

        // Returns true the first time a key is seen (so each alert fires once).
        public bool TryMarkAlert(string key)
        {
            if (!_alerts.Add(key)) return false;
            _dirty = true;
            return true;
        }

        public void Clear()
        {
            _days.Clear(); _alerts.Clear(); _dirty = true; Save();
        }
    }
}
