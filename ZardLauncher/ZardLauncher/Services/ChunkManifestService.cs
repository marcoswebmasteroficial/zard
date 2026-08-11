using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ZardLauncher.Models;

namespace ZardLauncher.Services
{
    public class ChunkManifestService
    {
        private static readonly HttpClient Http = HttpClientProvider.Instance;

        public async Task<ChunkManifest> GetManifestAsync(string manifestUrl)
        {
            string json = await Http.GetStringAsync(manifestUrl);
            var manifest = JsonSerializer.Deserialize<ChunkManifest>(json);

            if (manifest == null)
                throw new InvalidOperationException("Não consegui ler o manifest — veio vazio ou em formato errado.");

            return manifest;
        }
    }
}
