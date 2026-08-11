using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Linq;
using System.Threading;
using ZardLauncher.Models;

namespace ZardLauncher.Services
{
    public class ManifestService
    {
        private static readonly HttpClient Http = HttpClientProvider.Instance;

        public async Task<GameManifest> GetManifestAsync(string manifestUrl)
        {
            string json = await Http.GetStringAsync(manifestUrl);
            var manifest = JsonSerializer.Deserialize<GameManifest>(json);

            if (manifest == null)
                throw new InvalidOperationException("Não consegui ler o manifest — veio vazio ou em formato errado.");

            return manifest;
        }

        public List<GameFileEntry> GetFilesNeedingDownload(GameManifest manifest, string baseDirectory)
        {
            var toDownload = new List<GameFileEntry>();

            foreach (var file in manifest.Files)
            {
                string localPath = Path.Combine(baseDirectory, file.Path);

                if (!File.Exists(localPath))
                {
                    toDownload.Add(file);
                    continue;
                }

                string localHash = ComputeSha256(localPath);
                if (!string.Equals(localHash, file.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    toDownload.Add(file);
                }
            }

            return toDownload;
        }

        public class DownloadProgressInfo
        {
            public long BytesDownloaded { get; set; }
            public long TotalBytes { get; set; }
            public string CurrentFile { get; set; } = string.Empty;
            public double SpeedBytesPerSecond { get; set; }
        }

        // Baixa cada arquivo da lista e salva na pasta local correta.
        public async Task DownloadFilesAsync(
     List<GameFileEntry> files,
     string baseDirectory,
     IProgress<DownloadProgressInfo> progress,
     int maxParallelDownloads = 4,
     int maxRetries = 3)
        {
            long totalBytes = 0;
            foreach (var f in files) totalBytes += f.Size;

            long bytesDownloadedSoFar = 0;
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            using var semaphore = new SemaphoreSlim(maxParallelDownloads);

            var downloadTasks = files.Select(async file =>
            {
                await semaphore.WaitAsync();
                try
                {
                    await DownloadSingleFileWithRetryAsync(
                        file, baseDirectory, progress, maxRetries,
                        () => Interlocked.Read(ref bytesDownloadedSoFar),
                        bytesRead =>
                        {
                            long totalSoFar = Interlocked.Add(ref bytesDownloadedSoFar, bytesRead);
                            double elapsed = Math.Max(stopwatch.Elapsed.TotalSeconds, 0.001);

                            progress.Report(new DownloadProgressInfo
                            {
                                BytesDownloaded = totalSoFar,
                                TotalBytes = totalBytes,
                                CurrentFile = file.Path,
                                SpeedBytesPerSecond = totalSoFar / elapsed
                            });
                        });
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(downloadTasks);
        }

        private async Task DownloadSingleFileWithRetryAsync(
    GameFileEntry file,
    string baseDirectory,
    IProgress<DownloadProgressInfo> progress,
    int maxRetries,
    Func<long> getCurrentTotal,
    Action<int> onBytesRead)
        {
            string destPath = Path.Combine(baseDirectory, file.Path);
            string? destDir = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(destDir))
                Directory.CreateDirectory(destDir);

            int attempt = 0;

            while (true)
            {
                attempt++;
                long bytesReadThisAttempt = 0;

                try
                {
                    using var response = await Http.GetAsync(file.Url, HttpCompletionOption.ResponseHeadersRead);
                    response.EnsureSuccessStatusCode();

                    await using var httpStream = await response.Content.ReadAsStreamAsync();
                    await using var fileStream = new FileStream(destPath, FileMode.Create, FileAccess.Write);

                    var buffer = new byte[81920];
                    int bytesRead;
                    while ((bytesRead = await httpStream.ReadAsync(buffer)) > 0)
                    {
                        await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead));
                        bytesReadThisAttempt += bytesRead;
                        onBytesRead(bytesRead);
                    }

                    return; // sucesso, sai do loop
                }
                catch (Exception) when (attempt < maxRetries)
                {
                    // desfaz o progresso contado nessa tentativa que falhou,
                    // pra não deixar a % "presa" acima do que realmente foi salvo
                    onBytesRead(-(int)bytesReadThisAttempt);

                    if (File.Exists(destPath))
                        File.Delete(destPath);

                    await Task.Delay(1000 * attempt); // espera um pouco mais a cada tentativa
                }
                // se estourou maxRetries, deixa a exceção estourar pra fora normalmente
            }
        }

        private static string ComputeSha256(string path)
        {
            using var stream = File.OpenRead(path);
            byte[] hashBytes = SHA256.HashData(stream);
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
    }
}