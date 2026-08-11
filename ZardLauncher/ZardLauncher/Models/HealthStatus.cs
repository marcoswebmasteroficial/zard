using System.Text.Json.Serialization;

namespace ZardLauncher.Models
{
    public class HealthStatus
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("database")]
        public string Database { get; set; } = string.Empty;
    }
}