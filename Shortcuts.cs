using System;
using System.IO;

namespace ClockMeter
{
    public enum ShortcutLocation { Desktop, StartMenu }

    public static class Shortcuts
    {
        private const string Name = "ClockMeter.lnk";

        public static string PathFor(ShortcutLocation where)
        {
            var folder = where == ShortcutLocation.Desktop
                ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                : Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            return System.IO.Path.Combine(folder, Name);
        }

        // Replace shortcuts named after the old app name ("Desktop Clock.lnk") with the new one.
        public static void MigrateLegacy()
        {
            foreach (var where in new[] { ShortcutLocation.Desktop, ShortcutLocation.StartMenu })
            {
                string old = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PathFor(where))!, "Desktop Clock.lnk");
                if (!File.Exists(old)) continue;
                try { File.Delete(old); Set(where, true); } catch { }
            }
        }

        public static bool Exists(ShortcutLocation where) => File.Exists(PathFor(where));

        public static void Set(ShortcutLocation where, bool enabled)
        {
            string path = PathFor(where);
            if (!enabled)
            {
                if (File.Exists(path)) File.Delete(path);
                return;
            }

            string? exe = Environment.ProcessPath;
            if (exe == null) return;

            Type? type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) throw new InvalidOperationException("Windows Script Host is not available.");
            dynamic shell = Activator.CreateInstance(type)!;
            try
            {
                dynamic link = shell.CreateShortcut(path);
                link.TargetPath = exe;
                link.WorkingDirectory = System.IO.Path.GetDirectoryName(exe);
                link.Description = "Always-on-top desktop digital clock";
                link.IconLocation = exe + ",0";
                link.Save();
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
            }
        }
    }
}
