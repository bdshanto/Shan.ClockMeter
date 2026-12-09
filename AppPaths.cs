using System;
using System.IO;

namespace ClockMeter
{
    // Folder for settings.json and usage.json. Versions before the rename to ClockMeter used
    // %AppData%\DesktopClock, so the files are copied over once so nothing is lost.
    public static class AppPaths
    {
        public static string Dir { get; } = Resolve();

        private static string Resolve()
        {
            // Optional override (portable use, testing): keep all data in this folder instead.
            string? custom = Environment.GetEnvironmentVariable("CLOCKMETER_DATA_DIR");
            if (!string.IsNullOrWhiteSpace(custom)) return custom;

            string root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(root, "ClockMeter");
            string old = Path.Combine(root, "DesktopClock");
            try
            {
                if (!Directory.Exists(dir) && Directory.Exists(old))
                {
                    Directory.CreateDirectory(dir);
                    foreach (var name in new[] { "settings.json", "usage.json" })
                    {
                        string src = Path.Combine(old, name);
                        if (File.Exists(src)) File.Copy(src, Path.Combine(dir, name));
                    }
                }
            }
            catch { /* fall back to a fresh start */ }
            return dir;
        }
    }
}
