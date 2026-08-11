using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ZardLauncher.Models
{
    public class ChunkManifest
    {
        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        [JsonPropertyName("chunkSize")]
        public long ChunkSize { get; set; }

        [JsonPropertyName("chunksBaseUrl")]
        public string ChunksBaseUrl { get; set; } = string.Empty;

        [JsonPropertyName("files")]
        public List<ChunkFileEntry> Files { get; set; } = new();
    }

    public class ChunkFileEntry
    {
        [JsonPropertyName("path")]
        public string Path { get; set; } = string.Empty;

        [JsonPropertyName("size")]
        public long Size { get; set; }

        [JsonPropertyName("chunks")]
        public List<ChunkInfo> Chunks { get; set; } = new();
    }

    public class ChunkInfo
    {
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [JsonPropertyName("sha256")]
        public string Sha256 { get; set; } = string.Empty;

        [JsonPropertyName("size")]
        public int Size { get; set; }
    }
}