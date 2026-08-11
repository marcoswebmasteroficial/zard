using CommunityToolkit.Mvvm.ComponentModel;
using Installer.Config;
using Installer.Helpers;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Installer.Models
{
    public class WelcomeViewModel : ObservableObject
    {
        private bool _isAlreadyInstalled;

        private readonly string[] _processTargets =
        {
            Path.GetFileNameWithoutExtension(AppConfig.MainExecutableName),
            Path.GetFileNameWithoutExtension(AppConfig.AppFolderName)
        };

        public bool IsAlreadyInstalled
        {
            get => _isAlreadyInstalled;
            private set => SetProperty(ref _isAlreadyInstalled, value);
        }

        public WelcomeViewModel()
        {
            _ = CheckExistingInstallationAsync();
        }

        private async Task CheckExistingInstallationAsync()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Application.Current.MainWindow?.Hide();
            });

            try
            {
                bool hasRunningProcess = _processTargets.Any(t =>
                    !string.IsNullOrWhiteSpace(t) &&
                    Process.GetProcessesByName(t).Any());

                if (hasRunningProcess)
                {
                    var killResult = MessageBox.Show(
                        "Para continuar, é necessário fechar processos em execução.\n\nDeseja fechar agora?",
                        "Aplicação em execução",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning
                    );

                    if (killResult == MessageBoxResult.No)
                    {
                        Application.Current.Shutdown();
                        return;
                    }

                    foreach (var p in _processTargets)
                        ProcessHelper.CloseRunningInstances(p);
                }

                bool isInstalled = InstallationCheckHelper.IsInstalledOnSystem(out string? installedPath);
                Debug.WriteLine($"[DEBUG] isInstalled = {isInstalled}");
                Debug.WriteLine($"[DEBUG] installedPath = {installedPath ?? "(null)"}");

                if (isInstalled && !string.IsNullOrEmpty(installedPath))
                {
                    IsAlreadyInstalled = true;

                    var uninstallResult = MessageBox.Show(
                        $"{AppConfig.AppDisplayName} já está instalado!\n\nDeseja desinstalar a versão atual para prosseguir com a nova instalação?",
                        "Instalação Detectada",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question
                    );

                    if (uninstallResult == MessageBoxResult.Yes)
                    {
                        await RunExternalUninstaller(installedPath);
                    }
                    else
                    {
                        Application.Current.Shutdown();
                        return;
                    }
                }
                else
                {
                    IsAlreadyInstalled = false;
                }
            }
            finally
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Application.Current.MainWindow?.Show();
                });
            }
        }

        private async Task RunExternalUninstaller(string installedPath)
        {
            string uninstallerPath = AppConfig.GetUninstallerPath(installedPath);

            if (!File.Exists(uninstallerPath))
            {
                MessageBox.Show("O arquivo de desinstalação não foi encontrado na pasta do sistema.", "Erro");
                return;
            }

            try
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Application.Current.MainWindow?.Hide();
                });

                await Task.Run(() =>
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = uninstallerPath,
                        UseShellExecute = true,
                        Verb = "runas",
                        WorkingDirectory = installedPath
                    };

                    using (var process = Process.Start(psi))
                        process?.WaitForExit();
                });

                IsAlreadyInstalled = false;

                MessageBox.Show(
                    "Desinstalação concluída. Agora podemos iniciar a nova instalação!",
                    "Sucesso",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao desinstalar: {ex.Message}", "Erro");
            }
            finally
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Application.Current.MainWindow?.Show();
                });
            }
        }
    }
}
