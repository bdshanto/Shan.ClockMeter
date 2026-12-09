using System;
using System.IO;
using System.Text.Json;

namespace DesktopClock
{
    public class Settings
    {
        public double Left { get; set; } = double.NaN;
        public double Top { get; set; } = double.NaN;
        public bool LicenseAccepted { get; set; } = false;
        public bool AutostartDefaultApplied { get; set; } = false;   // "Start with Windows" is switched on once, on first run
        public bool Locked { get; set; } = false;
        public bool Use24Hour { get; set; } = false;
        public bool ShowSeconds { get; set; } = true;
        public bool ShowDate { get; set; } = true;
        public double Width { get; set; } = 300;
        public double Height { get; set; } = 110;
        public string ColorHex { get; set; } = "#FFFFFF";
        public double Opacity { get; set; } = 1.0;

        // Network meter
        public bool ShowNetwork { get; set; } = true;
        public bool SpeedInBits { get; set; } = false;
        public string NetworkAdapterId { get; set; } = "";   // empty = all physical adapters
        public double DailyLimitGb { get; set; } = 0;        // 0 = no limit
        public double MonthlyLimitGb { get; set; } = 0;

        private static string FilePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DesktopClock", "settings.json");

        public static Settings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
            }
            catch { }
            return new Settings();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }
    }
}
