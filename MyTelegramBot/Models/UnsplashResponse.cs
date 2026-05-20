using System.Text.Json.Serialization;
using System.Collections.Generic;

namespace MyTelegramBot.Models
{
    public class UnsplashSearchResponse
    {
        [JsonPropertyName("results")]
        public List<UnsplashPhoto> Results { get; set; } = new();
    }

    public class UnsplashPhoto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("urls")]
        public UnsplashUrls Urls { get; set; } = new();

        [JsonPropertyName("user")]
        public UnsplashUser User { get; set; } = new();
    }

    public class UnsplashUrls
    {
        [JsonPropertyName("regular")]
        public string Regular { get; set; } = string.Empty;

        [JsonPropertyName("full")]
        public string Full { get; set; } = string.Empty;
    }

    public class UnsplashUser
    {
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;
    }
}