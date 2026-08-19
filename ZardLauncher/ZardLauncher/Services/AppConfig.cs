using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZardLauncher.Services
{
    public static class AppConfig
    {
        public const string ServerBaseUrl = "http://localhost:3000";
        public const string LoginUrl = $"{ServerBaseUrl}/auth/login";
        public const string MeUrl = $"{ServerBaseUrl}/auth/me";
        public const string GameExecutableName = "Zard.exe";
        public const string ManifestUrl = $"{ServerBaseUrl}/patch/manifest.json";
        public const string NewsUrl = $"{ServerBaseUrl}/news";
        public const string HealthUrl = $"{ServerBaseUrl}/health";
    }
}
