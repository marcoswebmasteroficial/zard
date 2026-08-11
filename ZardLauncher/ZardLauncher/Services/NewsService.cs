using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using ZardLauncher.Models;

namespace ZardLauncher.Services
{
    public class NewsService
    {
        private static readonly HttpClient Http = HttpClientProvider.Instance;

        public async Task<List<NewsItemDto>> GetNewsAsync(string newsUrl)
        {
            string json = await Http.GetStringAsync(newsUrl);
            var news = JsonSerializer.Deserialize<List<NewsItemDto>>(json);
            return news ?? new List<NewsItemDto>();
        }
    }
}
