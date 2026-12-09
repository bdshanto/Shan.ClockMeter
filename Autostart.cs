using Microsoft.Win32;

namespace ClockMeter
{
    public static class Autostart
    {
        private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "ClockMeter";

        // Versions before the rename registered the value "DesktopClock". Carry an enabled
        // startup entry over to the new name and remove the old one.
        public static void MigrateLegacy()
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath, true);
            if (key == null || key.GetValue("DesktopClock") == null) return;
            key.DeleteValue("DesktopClock", false);
            key.SetValue(ValueName, "\"" + System.Environment.ProcessPath + "\"");
        }

        public static bool IsEnabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return key?.GetValue(ValueName) != null;
        }

        public static void Set(bool enabled)
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath, true);
            if (key == null) return;
            if (enabled)
                key.SetValue(ValueName, "\"" + System.Environment.ProcessPath + "\"");
            else
                key.DeleteValue(ValueName, false);
        }
    }
}
