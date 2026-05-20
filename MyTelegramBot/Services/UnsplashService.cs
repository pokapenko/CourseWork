using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using MyTelegramBot.Models;

namespace MyTelegramBot.Services
{
    public class UnsplashService
    {
        private readonly HttpClient _httpClient = new HttpClient();

        private readonly string _accessKey = "WmzUh-zRlK7XA-nS_jx28BHvd_I-LvrUlzjMCReXYjI";

        // 1-Й GET ЗАПИТ
        public async Task<UnsplashPhoto?> SearchPhotoAsync(string query)
        {
            string url = $"https://api.unsplash.com/search/photos?query={query}&per_page=1&client_id={_accessKey}";

            var response = await _httpClient.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var searchResult = JsonSerializer.Deserialize<UnsplashSearchResponse>(json);
                if (searchResult != null && searchResult.Results.Count > 0)
                {
                    return searchResult.Results[0];
                }
            }
            return null;
        }

        // 2-Й GET ЗАПИТ
        public async Task<UnsplashPhoto?> GetRandomPhotoAsync(string query)
        {
            string url = $"https://api.unsplash.com/photos/random?query={query}&client_id={_accessKey}";

            var response = await _httpClient.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<UnsplashPhoto>(json);
            }
            return null;
        }

        // 3-Й GET ЗАПИТ
        public async Task<UnsplashPhoto?> GetPhotoDetailsAsync(string photoId)
        {
            string url = $"https://api.unsplash.com/photos/{photoId}?client_id={_accessKey}";

            var response = await _httpClient.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<UnsplashPhoto>(json);
            }
            return null;
        }

        // 4-Й GET ЗАПИТ
        public async Task<List<UnsplashPhoto>?> GetUserPhotosAsync(string username)
        {
            string url = $"https://api.unsplash.com/users/{username}/photos?per_page=3&client_id={_accessKey}";

            var response = await _httpClient.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<List<UnsplashPhoto>>(json);
            }
            return null;
        }

        // 5-Й GET ЗАПИТ
        public async Task<List<UnsplashPhoto>?> GetRelatedPhotosAsync(string photoId)
        {
            string url = $"https://api.unsplash.com/photos/{photoId}/related?per_page=3&client_id={_accessKey}";

            var response = await _httpClient.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var relatedResult = JsonSerializer.Deserialize<UnsplashSearchResponse>(json);
                if (relatedResult != null && relatedResult.Results != null)
                {
                    return relatedResult.Results;
                }
            }
            return null;
        }
    }
}