using Microsoft.Win32;

namespace DesktopClock
{
    public static class Autostart
    {
        private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "DesktopClock";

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
