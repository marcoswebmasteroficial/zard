using System.Diagnostics;

namespace Installer.Helpers
{
    public static class ProcessHelper
    {
        public static void CloseRunningInstances(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName))
                return;

            var processes = Process.GetProcessesByName(processName);

            foreach (var process in processes)
            {
                try
                {
                    if (process.HasExited)
                        continue;

                    if (process.MainWindowHandle != IntPtr.Zero)
                    {
                        process.CloseMainWindow();

                        if (process.WaitForExit(5000))
                            continue;
                    }

                    process.Kill(entireProcessTree: true);
                    process.WaitForExit();
                }
                catch
                {
                    Environment.Exit(1);
                }
                finally
                {
                    process.Dispose();
                }
            }
        }
    }
}