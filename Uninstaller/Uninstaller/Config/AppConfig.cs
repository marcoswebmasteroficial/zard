using System;
using System.IO;
using System.Reflection;

namespace Uninstaller.Config 
{
    public static class AppConfig
    {
        private static readonly Assembly EntryAssembly = Assembly.GetExecutingAssembly();

        public const string AppDisplayName = "Zard Online";
        public const string MainExecutableName = "Launcher.exe";
        public const string UninstallerExecutableName = "uninstaller.exe";

        public static string GetInstalledExePath(string installDir) => Path.Combine(installDir, MainExecutableName);
    }
}