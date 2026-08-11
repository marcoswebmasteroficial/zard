using System.Diagnostics;
using System.IO;
using Installer.Config;
using Installer.Helpers;

namespace Installer.Services
{
    public sealed class InstallerService
    {
        private CancellationTokenSource? _cts;

        public CancellationToken Start()
        {
            _cts = new CancellationTokenSource();
            return _cts.Token;
        }

        public void Cancel()
        {
            _cts?.Cancel();
        }

        public async Task InstallAsync(string installDirectory, Action<int> reportProgress)
        {
            var token = Start();

            try
            {

                reportProgress(10);

                await Task.Run(() =>
                {
                    if (Directory.Exists(AppConfig.TempDirectory))
                        Directory.Delete(AppConfig.TempDirectory, true);

                    Directory.CreateDirectory(AppConfig.TempDirectory);
                }, token);

                reportProgress(20);

                var progressHandler = new Progress<int>(p => reportProgress(20 + (int)(p * 0.4)));

                await Task.Run(() =>
                    ZipHelper.ExtractPayload(AppConfig.TempDirectory, progressHandler),
                token);

                reportProgress(60);

                Directory.CreateDirectory(installDirectory);

                await Task.Run(() =>
                    FileHelper.MoveFromTempToFinal(installDirectory),
                token);

                reportProgress(75);

                CreateShortcuts(installDirectory);

                reportProgress(85);

                RegisterApplication(installDirectory);

                reportProgress(100);

                await Task.Run(() =>
                {
                    if (Directory.Exists(AppConfig.TempDirectory))
                        Directory.Delete(AppConfig.TempDirectory, true);
                }, token);
            }
            catch (OperationCanceledException)
            {
                await Task.Run(() =>
                {
                    if (Directory.Exists(AppConfig.TempDirectory))
                        Directory.Delete(AppConfig.TempDirectory, true);
                });

                throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro na instalação: {ex.Message}");

                await Task.Run(() =>
                {
                    if (Directory.Exists(AppConfig.TempDirectory))
                        Directory.Delete(AppConfig.TempDirectory, true);
                });

                throw;
            }
        }

        private void CreateShortcuts(string installDirectory)
        {
            try
            {
                Debug.WriteLine("Criando atalhos...");
                string exePath = AppConfig.GetInstalledExePath(installDirectory);

                ShortcutHelper.CreateStartMenuShortcut(
                    AppConfig.AppDisplayName,
                    exePath,
                    installDirectory
                );

                ShortcutHelper.CreateDesktopShortcut(
                    AppConfig.AppDisplayName,
                    exePath,
                    installDirectory
                );

                Debug.WriteLine("Atalhos criados com sucesso.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"FALHA AO CRIAR ATALHOS: {ex.Message}");
                throw;
            }
        }

        private void RegisterApplication(string installDirectory)
        {
            try
            {
                Debug.WriteLine("Registrando aplicação...");

                RegistryHelper.RegisterApplication(installDirectory);

                Debug.WriteLine("Aplicação registrada com sucesso.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"FALHA AO REGISTRAR: {ex.Message}");
                throw;
            }
        }

        public async Task FinalizeInstallation(string installDirectory, bool createShortcut, bool launchApp)
        {
            if (string.IsNullOrEmpty(installDirectory))
            {
                Debug.WriteLine("ERRO: O diretório de instalação está vazio!");
                return;
            }

            string exePath = AppConfig.GetInstalledExePath(installDirectory);

            if (launchApp && File.Exists(exePath))
            {
                Debug.WriteLine("Iniciando aplicação...");

                await Task.Run(() =>
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = AppConfig.MainExecutableName,
                        WorkingDirectory = installDirectory,
                        UseShellExecute = true
                    });
                });
            }
        }
    }
}
