using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace ZardLauncher.Services
{
    public static class HttpClientProvider
    {
        public static readonly HttpClient Instance = new()
        {
            Timeout = TimeSpan.FromMinutes(10)
        };

        static HttpClientProvider()
        {
            Instance.DefaultRequestHeaders.UserAgent.ParseAdd("ZardLauncher/1.0");
        }
    }
}
