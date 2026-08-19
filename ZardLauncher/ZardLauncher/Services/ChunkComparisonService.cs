using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using ZardLauncher.Models;

namespace ZardLauncher.Services
{
    public class PendingChunk
    {
        public ChunkFileEntry File { get; set; } = null!;
        public ChunkInfo Chunk { get; set; } = null!;
    }

    public class ChunkComparisonService
    {
        public List<PendingChunk> GetChunksNeedingDownload(ChunkManifest manifest, string baseDirectory, long chunkSize)
        {
            var pending = new List<PendingChunk>();

            foreach (var file in manifest.Files)
            {
                string localPath = Path.Combine(baseDirectory, file.Path);

                if (!File.Exists(localPath))
                {
                    foreach (var chunk in file.Chunks)
                        pending.Add(new PendingChunk { File = file, Chunk = chunk });
                    continue;
                }

                using var stream = System.IO.File.OpenRead(localPath);
                var buffer = new byte[chunkSize];

                foreach (var chunk in file.Chunks)
                {
                    long offset = (long)chunk.Index * chunkSize;

                    if (offset >= stream.Length)
                    {
                        pending.Add(new PendingChunk { File = file, Chunk = chunk });
                        continue;
                    }

                    stream.Seek(offset, SeekOrigin.Begin);
                    int bytesRead = stream.Read(buffer, 0, chunk.Size);

                    string localHash = ComputeSha256(buffer, bytesRead);

                    if (!string.Equals(localHash, chunk.Sha256, StringComparison.OrdinalIgnoreCase))
                    {
                        pending.Add(new PendingChunk { File = file, Chunk = chunk });
                    }
                }
            }

            return pending;
        }

        private static string ComputeSha256(byte[] data, int length)
        {
            byte[] hashBytes = SHA256.HashData(data.AsSpan(0, length));
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
    }
}