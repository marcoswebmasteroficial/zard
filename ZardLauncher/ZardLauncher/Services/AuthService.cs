using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace ZardLauncher.Services
{
    public class LoginResponse
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;
    }

    public class AuthService
    {
        private static readonly HttpClient Http = HttpClientProvider.Instance;

        public async Task<string> LoginAsync(string username, string password)
        {
            var body = JsonSerializer.Serialize(new { username, password });
            var content = new StringContent(body, Encoding.UTF8, "application/json");

            var response = await Http.PostAsync(AppConfig.LoginUrl, content);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                string errorMessage = "Usuário ou senha inválidos.";
                try
                {
                    using var doc = JsonDocument.Parse(responseText);
                    if (doc.RootElement.TryGetProperty("message", out var msg))
                        errorMessage = msg.GetString() ?? errorMessage;
                }
                catch { }

                throw new AuthException(errorMessage);
            }

            var login = JsonSerializer.Deserialize<LoginResponse>(responseText);
            if (login == null || string.IsNullOrEmpty(login.Token))
                throw new AuthException("Resposta inválida do servidor.");

            return login.Token;
        }

        public async Task<bool> IsTokenValidAsync(string token)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, AppConfig.MeUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                using var response = await Http.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return true;
            }
        }
    }

    public class AuthException : System.Exception
    {
        public AuthException(string message) : base(message) { }
    }
}