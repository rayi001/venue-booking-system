using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;

namespace VenueBookingSystem.Web.Services
{
    public class ApiVenueService : IVenueService
    {
        private readonly HttpClient _httpClient;
        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiVenueService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<VenueDto>> GetVenuesAsync(VenueFilterRequest? filter = null)
        {
            var query = new List<string>();
            if (filter != null)
            {
                if (!string.IsNullOrWhiteSpace(filter.SearchQuery)) query.Add($"search={Uri.EscapeDataString(filter.SearchQuery)}");
                if (filter.MinCapacity.HasValue) query.Add($"minCapacity={filter.MinCapacity.Value}");
                if (!string.IsNullOrWhiteSpace(filter.Type)) query.Add($"roomType={Uri.EscapeDataString(filter.Type)}");
                if (filter.Date.HasValue) query.Add($"date={filter.Date.Value:yyyy-MM-dd}");
                if (filter.StartTime.HasValue) query.Add($"startTime={filter.StartTime.Value}");
                if (filter.EndTime.HasValue) query.Add($"endTime={filter.EndTime.Value}");
            }

            var url = "Venue" + (query.Count > 0 ? "?" + string.Join("&", query) : "");
            var result = await _httpClient.GetFromJsonAsync<List<VenueDto>>(url, _jsonOptions);
            return result ?? new List<VenueDto>();
        }

        public async Task<VenueDto?> GetVenueByIdAsync(Guid id)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<VenueDto>($"Venue/{id}", _jsonOptions);
            }
            catch
            {
                return null;
            }
        }

        public async Task<VenueDto> CreateVenueAsync(CreateVenueRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync("Venue", request);
            response.EnsureSuccessStatusCode();
            var venue = await response.Content.ReadFromJsonAsync<VenueDto>(_jsonOptions);
            return venue ?? throw new InvalidOperationException("Failed to deserialize created venue.");
        }

        public async Task<VenueDto> UpdateVenueAsync(Guid id, UpdateVenueRequest request)
        {
            var response = await _httpClient.PutAsJsonAsync($"Venue/{id}", request);
            response.EnsureSuccessStatusCode();
            var venue = await response.Content.ReadFromJsonAsync<VenueDto>(_jsonOptions);
            return venue ?? throw new InvalidOperationException("Failed to deserialize updated venue.");
        }

        public async Task<VenueDto> ToggleMaintenanceAsync(Guid id)
        {
            var response = await _httpClient.PutAsync($"Venue/{id}/toggle-maintenance", null);
            response.EnsureSuccessStatusCode();
            var venue = await response.Content.ReadFromJsonAsync<VenueDto>(_jsonOptions);
            return venue ?? throw new InvalidOperationException("Failed to deserialize toggled venue.");
        }

        public async Task<bool> DeleteVenueAsync(Guid id)
        {
            var response = await _httpClient.DeleteAsync($"Venue/{id}");
            return response.IsSuccessStatusCode;
        }

        public async Task<List<FeatureDto>> GetAllFeaturesAsync()
        {
            var result = await _httpClient.GetFromJsonAsync<List<FeatureDto>>("Feature", _jsonOptions);
            return result ?? new List<FeatureDto>();
        }

        public async Task<FeatureDto> CreateFeatureAsync(string name, string description)
        {
            var response = await _httpClient.PostAsJsonAsync("Feature", new { Name = name, Description = description });
            response.EnsureSuccessStatusCode();
            var feature = await response.Content.ReadFromJsonAsync<FeatureDto>(_jsonOptions);
            return feature ?? throw new InvalidOperationException("Failed to deserialize created feature.");
        }
    }
}
