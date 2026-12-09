using System;
using System.Globalization;

namespace DesktopClock
{
    public static class NetFormat
    {
        // Speeds: bytes/s (binary units) or bits/s (decimal units, like ISP speeds).
        public static string Speed(double bytesPerSec, bool bits)
        {
            if (bytesPerSec < 0 || double.IsNaN(bytesPerSec)) bytesPerSec = 0;
            if (bits)
            {
                double v = bytesPerSec * 8;
                string[] units = { "bps", "Kbps", "Mbps", "Gbps" };
                return Scale(v, 1000, units);
            }
            string[] byteUnits = { "B/s", "KB/s", "MB/s", "GB/s" };
            return Scale(bytesPerSec, 1024, byteUnits);
        }

        // Totals in bytes (binary units).
        public static string Bytes(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            return Scale(Math.Max(0, bytes), 1024, units);
        }

        private static string Scale(double value, double step, string[] units)
        {
            int i = 0;
            while (value >= step && i < units.Length - 1) { value /= step; i++; }
            string number = i == 0 ? value.ToString("0", CultureInfo.CurrentCulture)
                          : value >= 100 ? value.ToString("0", CultureInfo.CurrentCulture)
                          : value >= 10 ? value.ToString("0.0", CultureInfo.CurrentCulture)
                          : value.ToString("0.00", CultureInfo.CurrentCulture);
            return number + " " + units[i];
        }
    }
}
