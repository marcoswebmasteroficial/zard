using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using ZardLauncher.Models;

namespace ZardLauncher.Services
{
    public class HealthService
    {
        private static readonly HttpClient Http = HttpClientProvider.Instance;

        public async Task<bool> IsServerOnlineAsync(string healthUrl)
        {
            try
            {
                string json = await Http.GetStringAsync(healthUrl);
                var health = JsonSerializer.Deserialize<HealthStatus>(json);
                return health?.Status == "ok";
            }
            catch
            {
                return false;
            }
        }
    }
}