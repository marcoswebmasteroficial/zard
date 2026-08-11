using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ZardLauncher.Models;
using System.Security.Cryptography;
using static ZardLauncher.Services.ManifestService;

namespace ZardLauncher.Services
{
    public class ChunkDownloadService
    {
        private static readonly HttpClient Http = HttpClientProvider.Instance;

        public async Task DownloadAndApplyChunksAsync(
     List<PendingChunk> pendingChunks,
     ChunkManifest manifest,
     string baseDirectory,
     IProgress<DownloadProgressInfo> progress,
     int maxParallelDownloads = 4,
     int maxRetries = 3)
        {
            if (pendingChunks.Count == 0)
                return;

            long totalBytes = pendingChunks.Sum(c => (long)c.Chunk.Size);
            long bytesDownloadedSoFar = 0;
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            string tempChunksFolder = Path.Combine(baseDirectory, ".tmp_chunks");
            Directory.CreateDirectory(tempChunksFolder);

            using var semaphore = new SemaphoreSlim(maxParallelDownloads);

            // Se qualquer chunk desistir de vez (esgotou as tentativas), cancela
            // todos os outros downloads em andamento, em vez de deixar cada um
            // falhar sozinho — evita ficar "lento demais" quando o servidor cai.
            using var giveUpSignal = new CancellationTokenSource();

            var downloadTasks = pendingChunks.Select(async pending =>
            {
                await semaphore.WaitAsync(giveUpSignal.Token);
                try
                {
                    string chunkUrl = $"{manifest.ChunksBaseUrl}/{pending.File.Path}/{pending.Chunk.Index:D4}.chunk";
                    string tempChunkPath = GetTempChunkPath(tempChunksFolder, pending.File.Path, pending.Chunk.Index);

                    string? tempChunkDir = Path.GetDirectoryName(tempChunkPath);
                    if (!string.IsNullOrEmpty(tempChunkDir))
                        Directory.CreateDirectory(tempChunkDir);

                    await DownloadWithRetryAsync(chunkUrl, tempChunkPath, pending.Chunk.Sha256, maxRetries, giveUpSignal);

                    long totalSoFar = Interlocked.Add(ref bytesDownloadedSoFar, pending.Chunk.Size);
                    double elapsed = Math.Max(stopwatch.Elapsed.TotalSeconds, 0.001);

                    progress.Report(new DownloadProgressInfo
                    {
                        BytesDownloaded = totalSoFar,
                        TotalBytes = totalBytes,
                        CurrentFile = pending.File.Path,
                        SpeedBytesPerSecond = totalSoFar / elapsed
                    });
                }
                catch (OperationCanceledException) when (giveUpSignal.IsCancellationRequested)
                {
                    // outro chunk já desistiu antes — não precisa lançar erro duplicado daqui
                }
                finally
                {
                    semaphore.Release();
                }
            });

            try
            {
                await Task.WhenAll(downloadTasks);
            }
            catch
            {
                // se algum chunk realmente falhou de vez (não só cancelado pelos outros),
                // relança pra quem chamou saber que o update não completou
                if (!giveUpSignal.IsCancellationRequested)
                    throw;

                throw new InvalidOperationException("Falha ao baixar atualização — verifique sua conexão e tente novamente.");
            }

            if (giveUpSignal.IsCancellationRequested)
                throw new InvalidOperationException("Falha ao baixar atualização — verifique sua conexão e tente novamente.");

            // Remonta cada arquivo afetado, juntando chunks reaproveitados
            // do arquivo antigo + chunks novos baixados, na ordem certa.
            var affectedFiles = pendingChunks.Select(p => p.File).DistinctBy(f => f.Path);

            foreach (var file in affectedFiles)
            {
                RebuildFile(file, baseDirectory, tempChunksFolder);
            }

            Directory.Delete(tempChunksFolder, true);
        }

        private async Task DownloadWithRetryAsync(string url, string destPath, int maxRetries, CancellationTokenSource giveUpSignal)
        {
            int attempt = 0;
            while (true)
            {
                attempt++;

                using var perAttemptTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(perAttemptTimeout.Token, giveUpSignal.Token);

                try
                {
                    byte[] data = await Http.GetByteArrayAsync(url, linked.Token);
                    await File.WriteAllBytesAsync(destPath, data);
                    return;
                }
                catch (OperationCanceledException) when (giveUpSignal.IsCancellationRequested)
                {
                    // outro chunk já desistiu — não adianta continuar tentando esse aqui
                    throw;
                }
                catch when (attempt < maxRetries)
                {
                    await Task.Delay(1000 * attempt);
                }
                catch
                {
                    // essa tentativa era a última — avisa todo mundo pra desistir também
                    giveUpSignal.Cancel();
                    throw;
                }
            }
        }

        private void RebuildFile(ChunkFileEntry file, string baseDirectory, string tempChunksFolder)
        {
            string finalPath = Path.Combine(baseDirectory, file.Path);
            string rebuildPath = finalPath + ".rebuilding";

            string? finalDir = Path.GetDirectoryName(finalPath);
            if (!string.IsNullOrEmpty(finalDir))
                Directory.CreateDirectory(finalDir);

            FileStream? oldFileStream = File.Exists(finalPath) ? File.OpenRead(finalPath) : null;

            using (var output = new FileStream(rebuildPath, FileMode.Create, FileAccess.Write))
            {
                foreach (var chunk in file.Chunks)
                {
                    string tempChunkPath = GetTempChunkPath(tempChunksFolder, file.Path, chunk.Index);

                    if (File.Exists(tempChunkPath))
                    {
                        // chunk foi baixado agora
                        byte[] data = File.ReadAllBytes(tempChunkPath);
                        output.Write(data, 0, data.Length);
                    }
                    else if (oldFileStream != null)
                    {
                        // chunk reaproveitado do arquivo antigo (não mudou)
                        long offset = GetChunkOffset(file, chunk.Index);
                        oldFileStream.Seek(offset, SeekOrigin.Begin);

                        var buffer = new byte[chunk.Size];
                        int read = oldFileStream.Read(buffer, 0, chunk.Size);
                        output.Write(buffer, 0, read);
                    }
                    else
                    {
                        throw new InvalidOperationException(
                            $"Chunk {chunk.Index} do arquivo '{file.Path}' não foi baixado e não existe arquivo antigo pra reaproveitar.");
                    }
                }
            }

            oldFileStream?.Dispose();

            if (File.Exists(finalPath))
                File.Delete(finalPath);
            File.Move(rebuildPath, finalPath);
        }

        private static long GetChunkOffset(ChunkFileEntry file, int chunkIndex)
        {
            long offset = 0;
            foreach (var c in file.Chunks)
            {
                if (c.Index == chunkIndex)
                    break;
                offset += c.Size;
            }
            return offset;
        }

        private static string GetTempChunkPath(string tempChunksFolder, string filePath, int chunkIndex)
        {
            return Path.Combine(tempChunksFolder, filePath, $"{chunkIndex:D4}.chunk");
        }

        private async Task DownloadWithRetryAsync(
            string url, string destPath, string expectedSha256, int maxRetries, CancellationTokenSource giveUpSignal)
        {
            int attempt = 0;
            while (true)
            {
                attempt++;

                using var perAttemptTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(perAttemptTimeout.Token, giveUpSignal.Token);

                try
                {
                    byte[] data = await Http.GetByteArrayAsync(url, linked.Token);

                    string actualHash = ComputeSha256(data);
                    if (!string.Equals(actualHash, expectedSha256, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException($"Hash não confere para '{url}' — arquivo corrompido no download.");
                    }

                    await File.WriteAllBytesAsync(destPath, data);
                    return;
                }
                catch (OperationCanceledException) when (giveUpSignal.IsCancellationRequested)
                {
                    throw;
                }
                catch when (attempt < maxRetries)
                {
                    await Task.Delay(1000 * attempt);
                }
                catch
                {
                    giveUpSignal.Cancel();
                    throw;
                }
            }
        }

        private static string ComputeSha256(byte[] data)
        {
            byte[] hashBytes = SHA256.HashData(data);
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
    }
}