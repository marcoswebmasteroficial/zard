using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using Uninstaller.Config;

namespace Uninstaller
{
    public partial class MainWindow : Window
    {
        private string AppDisplayName => AppConfig.AppDisplayName;
        private const string RegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

        public MainWindow()
        {
            InitializeComponent();
        }

        protected override async void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);
            await Task.Delay(500);
            await ExecuteUninstallAsync();
        }

        private async Task ExecuteUninstallAsync()
        {
            try
            {
                string installDir = AppDomain.CurrentDomain.BaseDirectory;

                StatusText.Text = "Verificando registro do sistema...";
                bool registryExists = await Task.Run(() => CheckRegistryExists(AppDisplayName));

                if (!registryExists)
                {
                    MessageBox.Show($"{AppDisplayName} não foi encontrado nos registros de instalação deste usuário.",
                                    "Desinstalação",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Warning);
                    Application.Current.Shutdown();
                    return;
                }

                StatusText.Text = "Removendo informações do registro...";
                await Task.Run(() => RemoveFromRegistry(AppDisplayName));

                StatusText.Text = "Excluindo arquivos instalados...";
                await Task.Run(() => DeleteDirectoryContents(installDir));

                StatusText.Text = "Concluído!";
                MessageBox.Show($"{AppDisplayName} foi removido com sucesso.",
                                "Desinstalação",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);

                SelfDestructAndCleanup(installDir);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao desinstalar: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                Application.Current.Shutdown();
            }
        }

        private static bool CheckRegistryExists(string appName)
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey($@"{RegistryPath}\{appName}");
                return key != null;
            }
            catch
            {
                return false;
            }
        }

        private static void RemoveFromRegistry(string appName)
        {
            try
            {
                using RegistryKey? baseKey = Registry.CurrentUser.OpenSubKey(RegistryPath, true);
                baseKey?.DeleteSubKeyTree(appName, false);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro ao limpar registro: " + ex.Message);
            }
        }

        private static void DeleteDirectoryContents(string directory)
        {
            string currentExe = Environment.ProcessPath!;
            DirectoryInfo dir = new(directory);

            if (!dir.Exists) return;

            foreach (FileInfo file in dir.GetFiles())
            {
                if (file.FullName.Equals(currentExe, StringComparison.OrdinalIgnoreCase))
                    continue;

                try { file.Delete(); } catch { }
            }

            foreach (DirectoryInfo subDir in dir.GetDirectories())
            {
                try { subDir.Delete(true); } catch { }
            }
        }

        private static void SelfDestructAndCleanup(string installDir)
        {
            try
            {
                string currentExePath = Environment.ProcessPath!;
                string tempBatchFile = Path.Combine(Path.GetTempPath(), "cleanup_app.bat");

                string batchContent = $@"
@echo off
set count=0
timeout /t 2 /nobreak > nul
del /f /q ""{currentExePath}""
:retry
rd /s /q ""{installDir.TrimEnd('\\')}""
if exist ""{installDir}"" (
    set /a count+=1
    if %count% GEQ 10 goto giveup
    timeout /t 1 /nobreak > nul
    goto retry
)
:giveup
del ""%~f0""
";

                File.WriteAllText(tempBatchFile, batchContent);

                ProcessStartInfo psi = new()
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c \"{tempBatchFile}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    WorkingDirectory = Path.GetTempPath()
                };

                Process.Start(psi);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Erro na autodestruição: " + ex.Message);
            }
            finally
            {
                Application.Current.Shutdown();
            }
        }
    }
}