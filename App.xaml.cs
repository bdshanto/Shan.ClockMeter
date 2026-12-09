using System.Threading;
using System.Windows;

namespace DesktopClock
{
    public partial class App : System.Windows.Application
    {
        private Mutex? _mutex;
        private TrayIcon? _tray;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _mutex = new Mutex(true, "DesktopClock.SingleInstance", out bool isNew);
            if (!isNew) { Shutdown(); return; }

            var settings = Settings.Load();

            // First run: show the MIT License and continue only once it is accepted.
            if (!settings.LicenseAccepted)
            {
                if (new LicenseWindow().ShowDialog() != true) { Shutdown(); return; }
                settings.LicenseAccepted = true;
                settings.Save();
            }

            var window = new MainWindow(settings);
            _tray = new TrayIcon(settings, window);
            window.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _tray?.Dispose();
            _mutex?.Dispose();
            base.OnExit(e);
        }
    }
}
