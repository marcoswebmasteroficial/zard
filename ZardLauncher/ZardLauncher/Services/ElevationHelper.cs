using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;

namespace ZardLauncher.Services
{
    public static class ElevationHelper
    {
        public static bool IsRunningAsAdministrator()
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }

        public static bool TryRelaunchElevated(string arguments = "")
        {
            string? exePath = Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrEmpty(exePath))
                return false;

            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = arguments,
                UseShellExecute = true,
                Verb = "runas"
            };

            try
            {
                Process.Start(startInfo);
                return true;
            }
            catch (Win32Exception)
            {
                return false;
            }
        }
    }
}
