using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DesktopClock
{
    public enum SpeedLabelPlacement { Below, Beside }

    public class Settings
    {
        public double Left { get; set; } = double.NaN;
        public double Top { get; set; } = double.NaN;
        public bool LicenseAccepted { get; set; } = false;
        public bool AutostartDefaultApplied { get; set; } = false;   // "Start with Windows" is switched on once, on first run
        public bool Locked { get; set; } = false;
        public bool Use24Hour { get; set; } = false;
        public bool ShowSeconds { get; set; } = false;
        public bool ShowDate { get; set; } = true;
        public double Width { get; set; } = 300;
        public double Height { get; set; } = 110;
        public string ColorHex { get; set; } = "#FFFFFF";
        public double Opacity { get; set; } = 1.0;

        // Fonts: the clock digits, and the smaller text (date and speed labels)
        public string ClockFont { get; set; } = "Consolas";
        public string LabelFont { get; set; } = "Segoe UI";

        // Network meter
        public bool ShowSpeedLabel { get; set; } = true;
        public bool ShowSpeedGraph { get; set; } = true;
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SpeedLabelPlacement SpeedPlacement { get; set; } = SpeedLabelPlacement.Below;

        // Older versions had a single switch for the label and graph together; read it once and drop it.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? ShowNetwork { get; set; }
        public bool SpeedInBits { get; set; } = false;
        public int UiRefreshSeconds { get; set; } = 1;       // how often labels and graph repaint: 1, 3 or 5 seconds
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
                {
                    var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
                    if (s.ShowNetwork is bool legacy) { s.ShowSpeedLabel = legacy; s.ShowSpeedGraph = legacy; s.ShowNetwork = null; }
                    return s;
                }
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
