using System.IO;
using System.IO.Compression;
using System.Reflection;
using Installer.Config;

namespace Installer.Helpers
{
    public static class ZipHelper
    {
        public static void ExtractPayload(string destinationPath, IProgress<int> progress)
        {
            var assembly = Assembly.GetExecutingAssembly();

            string resourcePath = $"{assembly.GetName().Name}.{AppConfig.ZipResourceName}";

            using Stream? zipStream = assembly.GetManifestResourceStream(resourcePath);

            if (zipStream == null)
                throw new Exception($"Recurso '{resourcePath}' não encontrado nos recursos incorporados.");

            using ZipArchive archive = new ZipArchive(zipStream);
            float totalFiles = archive.Entries.Count;
            float extracted = 0;

            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string fullPath = Path.Combine(destinationPath, entry.FullName);
                string? directory = Path.GetDirectoryName(fullPath);

                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                if (!string.IsNullOrEmpty(entry.Name))
                    entry.ExtractToFile(fullPath, true);

                extracted++;
                progress?.Report((int)((extracted / totalFiles) * 100));

            }
        }
    }
}