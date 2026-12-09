using System;
using System.Reflection;

namespace DesktopClock
{
    // Who made the app and where to find them, plus the running version.
    public static class AboutInfo
    {
        public const string AppName = "Shan Desktop Clock";
        public const string Developer = "Hasibul Islam Shanto";
        public const string GitHubUrl = "https://github.com/bdshanto";
        public const string LinkedInUrl = "";   // set to the full LinkedIn profile URL to show the link
        public const string ProjectUrl = "https://github.com/bdshanto/shan-desktop-clock";

        // "1.0.3" from the build, without the "+commit" suffix the SDK appends.
        public static string Version
        {
            get
            {
                var asm = typeof(AboutInfo).Assembly;
                var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
                if (!string.IsNullOrEmpty(info)) return info.Split('+')[0];
                return asm.GetName().Version?.ToString(3) ?? "1.0.0";
            }
        }
    }
}
