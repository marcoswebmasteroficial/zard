using System;
using System.Diagnostics;
using System.IO;
using Installer.Config;
using Microsoft.Win32;

namespace Installer.Helpers
{
    public static class InstallationCheckHelper
    {
        private static readonly string UninstallKey =
            $@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{AppConfig.AppDisplayName}";

        public static bool IsInstalledOnSystem(out string? installedPath)
        {
            installedPath = null;

            try
            {
                Debug.WriteLine($"Verificando instalação no Registry: {UninstallKey}");

                installedPath = CheckRegistryKey(Registry.LocalMachine);
                if (installedPath != null)
                {
                    Debug.WriteLine($"Instalação encontrada em HKLM: {installedPath}");
                    return true;
                }

                installedPath = CheckRegistryKey(Registry.CurrentUser);
                if (installedPath != null)
                {
                    Debug.WriteLine($"Instalação encontrada em HKCU: {installedPath}");
                    return true;
                }

                Debug.WriteLine("Nenhuma instalação encontrada no sistema.");
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao verificar instalação: {ex.Message}");
                return false;
            }
        }


        public static bool IsInstalledInDirectory(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
                return false;

            try
            {
                string exePath = AppConfig.GetInstalledExePath(directory);
                bool exists = Directory.Exists(directory) && File.Exists(exePath);

                Debug.WriteLine($"Verificando diretório {directory}: {(exists ? "Instalado" : "Não instalado")}");
                return exists;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao verificar diretório: {ex.Message}");
                return false;
            }
        }


        public static InstallationInfo? GetInstallationInfo()
        {
            try
            {
                if (IsInstalledOnSystem(out string? path) && !string.IsNullOrEmpty(path))
                {
                    return new InstallationInfo
                    {
                        InstallPath = path,
                        ExecutablePath = AppConfig.GetInstalledExePath(path),
                        Version = GetInstalledVersion(path),
                        InstallDate = GetInstallDate(path)
                    };
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao obter informações: {ex.Message}");
            }

            return null;
        }

        private static string? CheckRegistryKey(RegistryKey rootKey)
        {
            try
            {
                using var key = rootKey.OpenSubKey(UninstallKey);
                {
                    if (key == null)
                        return null;

                    string? installLocation = key.GetValue("InstallLocation") as string;

                    if (string.IsNullOrEmpty(installLocation))
                        return null;

                    // Verificar se o executável existe
                    string exePath = AppConfig.GetInstalledExePath(installLocation);
                    if (File.Exists(exePath))
                    {
                        return installLocation;
                    }

                    Debug.WriteLine($"Registro encontrado mas executável não existe: {exePath}");
                }
            }
            catch (UnauthorizedAccessException)
            {
                Debug.WriteLine("Acesso negado ao Registry. Pode precisar de privilégios administrativos.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao ler Registry: {ex.Message}");
            }

            return null;
        }

        private static string GetInstalledVersion(string installPath)
        {
            try
            {
                string exePath = AppConfig.GetInstalledExePath(installPath);
                if (File.Exists(exePath))
                {
                    var versionInfo = FileVersionInfo.GetVersionInfo(exePath);
                    return versionInfo.FileVersion ?? "Desconhecida";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao obter versão: {ex.Message}");
            }

            return "Desconhecida";
        }

        private static DateTime? GetInstallDate(string installPath)
        {
            try
            {
                string exePath = AppConfig.GetInstalledExePath(installPath);
                if (File.Exists(exePath))
                {
                    return File.GetCreationTime(exePath);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao obter data: {ex.Message}");
            }

            return null;
        }
    }

    public class InstallationInfo
    {
        public string InstallPath { get; set; } = string.Empty;
        public string ExecutablePath { get; set; } = string.Empty;
        public string Version { get; set; } = "Desconhecida";
        public DateTime? InstallDate { get; set; }

        public override string ToString()
        {
            return $"Caminho: {InstallPath}\n" +
                   $"Versão: {Version}\n" +
                   $"Data: {InstallDate?.ToString("dd/MM/yyyy HH:mm") ?? "Desconhecida"}";
        }
    }
}