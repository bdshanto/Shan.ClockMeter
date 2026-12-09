using System;
using System.Threading;
using System.Windows;

namespace ClockMeter
{
    public partial class App : System.Windows.Application
    {
        private Mutex? _mutex;
        private TrayIcon? _tray;
        private NetworkMonitor? _net;
        private UsageStore? _usage;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _mutex = new Mutex(true, "ClockMeter.SingleInstance", out bool isNew);
            if (!isNew) { Shutdown(); return; }

            var settings = Settings.Load();
            // Not in portable/test mode (CLOCKMETER_DATA_DIR), which must not touch the registry or shortcuts.
            if (Environment.GetEnvironmentVariable("CLOCKMETER_DATA_DIR") == null)
            {
                try { Autostart.MigrateLegacy(); Shortcuts.MigrateLegacy(); } catch { }
            }

            // First run: show the MIT License and continue only once it is accepted.
            if (!settings.LicenseAccepted)
            {
                if (new LicenseWindow().ShowDialog() != true) { Shutdown(); return; }
                settings.LicenseAccepted = true;
                settings.Save();
            }

            // "Start with Windows" is on by default: switch it on once, then leave it to the user's choice.
            if (!settings.AutostartDefaultApplied)
            {
                try
                {
                    string? exe = Environment.ProcessPath;
                    if (exe != null && string.Equals(System.IO.Path.GetFileName(exe), "ClockMeter.exe", StringComparison.OrdinalIgnoreCase))
                        Autostart.Set(true);
                }
                catch { }
                settings.AutostartDefaultApplied = true;
                settings.Save();
            }

            _usage = UsageStore.Load();
            _net = new NetworkMonitor(settings, _usage);
            var window = new MainWindow(settings, _net);
            _tray = new TrayIcon(settings, window, _net, _usage);
            window.Show();
            _net.Start();

            // Startup leaves a lot of one-time memory behind. Hand it back shortly after launch, then now and then.
            var trim = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
            trim.Tick += (_, _) => { NativeMethods.TrimMemory(); trim.Interval = TimeSpan.FromMinutes(10); };
            trim.Start();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _tray?.Dispose();
            _net?.Dispose();   // also saves the usage history
            _mutex?.Dispose();
            base.OnExit(e);
        }
    }
}
