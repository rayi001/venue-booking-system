using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;

namespace VenueBookingSystem.Web.Services
{
    public class ApiVenueService : IVenueService
    {
        private readonly HttpClient _httpClient;

        public ApiVenueService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<VenueDto>> GetVenuesAsync(VenueFilterRequest? filter = null)
        {
            try
            {
                var queryParams = new List<string>();
                if (filter != null)
                {
                    if (!string.IsNullOrEmpty(filter.SearchQuery)) queryParams.Add($"SearchQuery={Uri.EscapeDataString(filter.SearchQuery)}");
                    if (filter.MinCapacity.HasValue) queryParams.Add($"MinCapacity={filter.MinCapacity.Value}");
                    if (!string.IsNullOrEmpty(filter.Type)) queryParams.Add($"Type={Uri.EscapeDataString(filter.Type)}");
                    if (filter.RequiredFeatureIds != null &&
                    filter.RequiredFeatureIds.Count > 0)
                    {
                        foreach (var featureId in filter.RequiredFeatureIds)
                        {
                            queryParams.Add(
                                $"RequiredFeatureIds={featureId}");
                        }
                    }
                }
                var url = "api/Venue" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
                var result = await _httpClient.GetFromJsonAsync<List<VenueDto>>(url);
                return result ?? new List<VenueDto>();
            }
            catch
            {
                return new List<VenueDto>();
            }
        }

        public async Task<VenueDto?> GetVenueByIdAsync(Guid id)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<VenueDto>($"api/Venue/{id}");
            }
            catch
            {
                return null;
            }
        }

        public async Task<VenueDto> CreateVenueAsync(CreateVenueRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync("api/Venue", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<VenueDto>())!;
        }

        public async Task<VenueDto> UpdateVenueAsync(Guid id, UpdateVenueRequest request)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/Venue/{id}", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<VenueDto>())!;
        }

        public async Task<VenueDto> ToggleMaintenanceAsync(Guid id)
        {
            var response = await _httpClient.PostAsync($"api/Venue/{id}/toggle-maintenance", null);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<VenueDto>())!;
        }

        public async Task<bool> DeleteVenueAsync(Guid id)
        {
            var response = await _httpClient.DeleteAsync($"api/Venue/{id}");
            return response.IsSuccessStatusCode;
        }

        public async Task<List<FeatureDto>> GetAllFeaturesAsync()
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<FeatureDto>>("api/Feature");
                return result ?? new List<FeatureDto>();
            }
            catch
            {
                return new List<FeatureDto>();
            }
        }

        public async Task<FeatureDto> CreateFeatureAsync(string name, string description)
        {
            var response = await _httpClient.PostAsJsonAsync("api/Feature", new { name, description });
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<FeatureDto>())!;
        }
    }
}
