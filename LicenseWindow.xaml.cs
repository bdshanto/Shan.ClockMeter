using System.IO;
using System.Reflection;
using System.Windows;

namespace DesktopClock
{
    public partial class LicenseWindow : Window
    {
        public LicenseWindow()
        {
            InitializeComponent();
            LicenseText.Text = LoadLicense();
        }

        private static string LoadLicense()
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LICENSE.txt");
            if (stream == null) return "MIT License. See https://opensource.org/license/mit";
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().Trim();
        }

        private void Continue_Click(object sender, RoutedEventArgs e) => DialogResult = true;

        private void Exit_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
