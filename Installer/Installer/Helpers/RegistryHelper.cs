
using Microsoft.Win32;
using System.IO;
using Installer.Config;

namespace Installer.Helpers
{
    public static class RegistryHelper
    {
        private const string UninstallPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

        public static void RegisterApplication(string installDirectory)
        {
          
            string exePath = AppConfig.GetInstalledExePath(installDirectory);

         
            string keyName = AppConfig.AppDisplayName;
            var fullKeyPath = $@"{UninstallPath}\{keyName}";

            try
            {

                using var key = Registry.CurrentUser.CreateSubKey(fullKeyPath, true);
                if (key == null) return;

                key.SetValue("DisplayName", AppConfig.AppDisplayName, RegistryValueKind.String);
                key.SetValue("DisplayVersion", AppConfig.FileVersion, RegistryValueKind.String);
                key.SetValue("InstallLocation", installDirectory, RegistryValueKind.String);
                key.SetValue("Publisher", AppConfig.Publisher, RegistryValueKind.String);
                key.SetValue("DisplayIcon", exePath, RegistryValueKind.String);
                var uninstallerPath = Path.Combine(installDirectory, "uninstaller.exe");
                key.SetValue("UninstallString", $"\"{uninstallerPath}\"", RegistryValueKind.String);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.Flush();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro Registry: {ex.Message}");
            }
        }

        public static void UnregisterApplication()
        {
            string keyName = AppConfig.AppDisplayName;
            Registry.CurrentUser.DeleteSubKeyTree($@"{UninstallPath}\{keyName}", false);
        }
    }
}