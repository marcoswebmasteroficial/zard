using System.IO;
using System.Reflection;
using Installer.Helpers;

namespace Installer.Config
{
    public static class AppConfig
    {
        private static readonly Assembly EntryAssembly =
      Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();

        public static string AppDisplayName =>
            EntryAssembly
                .GetCustomAttribute<AssemblyTitleAttribute>()!.Title;
        public static string Publisher =>
          EntryAssembly.GetCustomAttribute<AssemblyCompanyAttribute>()!.Company;
        public static string AppVersion =>
            EntryAssembly
                .GetCustomAttribute<AssemblyFileVersionAttribute>()!
                .Version;
        public static string FileVersion =>
          EntryAssembly
              .GetCustomAttribute<AssemblyFileVersionAttribute>()!
              .Version;

        public static readonly string AppFolderName =
                    Characters.RemoveAccentsAndSpecial(AppDisplayName).Replace(" ", string.Empty);
        public const string MainExecutableName = "Launcher.exe";
        public const string UninstallerExecutableName = "uninstaller.exe";
        public const string ZipResourceName = "Files.zip";

        public static readonly string TempDirectory =
      Path.Combine(
          Path.GetTempPath(),
          AppFolderName + "_Installer"
      );
        public static string GetInstalledExePath(string installDir) => CombinePath(installDir, MainExecutableName);
        public static string GetUninstallerPath(string installDir) => CombinePath(installDir, UninstallerExecutableName);

        private static string CombinePath(string dir, string file) => Path.Combine(dir ?? string.Empty, file);

    }
}
