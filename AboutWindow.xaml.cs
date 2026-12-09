using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media.Imaging;

namespace DesktopClock
{
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();
            Title = "About " + AboutInfo.AppName;
            NameText.Text = AboutInfo.AppName;
            VersionText.Text = "Version " + AboutInfo.Version;
            DevText.Text = AboutInfo.Developer;

            GitHubLink.Tag = AboutInfo.GitHubUrl;
            LinkedInLink.Tag = AboutInfo.LinkedInUrl;
            ProjectLink.Tag = AboutInfo.ProjectUrl;
            if (string.IsNullOrEmpty(AboutInfo.LinkedInUrl)) LinkedInHost.Visibility = Visibility.Collapsed;

            try
            {
                using var s = typeof(AboutWindow).Assembly.GetManifestResourceStream("app.ico")!;
                var frame = new IconBitmapDecoder(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
                BitmapFrame best = frame[0];
                foreach (var f in frame) if (f.PixelWidth > best.PixelWidth) best = f;
                Logo.Source = best;
            }
            catch { /* the logo is decoration only */ }
        }

        private void Link_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Hyperlink { Tag: string url } && url.StartsWith("https://", StringComparison.Ordinal))
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
            }
        }
    }
}
