using System.IO;
using System.Runtime.InteropServices;

namespace Installer.Helpers
{
    public static class ShortcutHelper
    {
        public static void CreateDesktopShortcut(
            string shortcutName,
            string targetPath,
            string? workingDirectory = null,
            string? iconPath = null)
        {
            var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            CreateShortcutInternal(shortcutName, targetPath, desktopPath, workingDirectory, iconPath);
        }

        public static void CreateStartMenuShortcut(
            string shortcutName,
            string targetPath,
            string? workingDirectory = null,
            string? iconPath = null)
        {
            var startMenuPath = Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
            var programsFolder = Path.Combine(startMenuPath, "Programs");
            Directory.CreateDirectory(programsFolder);

            CreateShortcutInternal(shortcutName, targetPath, programsFolder, workingDirectory, iconPath);
        }

        private static void CreateShortcutInternal(
            string shortcutName,
            string targetPath,
            string folderPath,
            string? workingDirectory,
            string? iconPath)
        {
            if (!File.Exists(targetPath))
                throw new FileNotFoundException("Executável não encontrado.", targetPath);

            var shortcutPath = Path.Combine(folderPath, $"{shortcutName}.lnk");

            var shellType = Type.GetTypeFromProgID("WScript.Shell")
                ?? throw new InvalidOperationException("WScript.Shell não disponível.");

            dynamic shell = Activator.CreateInstance(shellType)!;
            try
            {
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                try
                {
                    shortcut.TargetPath = targetPath;
                    shortcut.WorkingDirectory = workingDirectory ?? Path.GetDirectoryName(targetPath);
                    shortcut.IconLocation = iconPath ?? targetPath;
                    shortcut.Save();
                }
                finally
                {
                    Marshal.FinalReleaseComObject(shortcut);
                }
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }
    }
}