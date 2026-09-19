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
    public class ApiDocumentTypeService : IDocumentTypeService
    {
        private readonly HttpClient _httpClient;
        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiDocumentTypeService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<DocumentTypeDto>> GetAllDocumentTypesAsync()
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<DocumentTypeDto>>("DocumentType", _jsonOptions);
                return result ?? new List<DocumentTypeDto>();
            }
            catch
            {
                return new List<DocumentTypeDto>();
            }
        }

        public async Task<DocumentTypeDto?> GetDocumentTypeByIdAsync(Guid id)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<DocumentTypeDto>($"DocumentType/{id}", _jsonOptions);
            }
            catch
            {
                return null;
            }
        }

        public async Task<DocumentTypeDto> CreateDocumentTypeAsync(CreateDocumentTypeRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync("DocumentType", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<DocumentTypeDto>(_jsonOptions)) ?? throw new InvalidOperationException("Failed to create document type.");
        }

        public async Task<DocumentTypeDto> UpdateDocumentTypeAsync(Guid id, UpdateDocumentTypeRequest request)
        {
            var response = await _httpClient.PutAsJsonAsync($"DocumentType/{id}", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<DocumentTypeDto>(_jsonOptions)) ?? throw new InvalidOperationException("Failed to update document type.");
        }

        public async Task<bool> DeleteDocumentTypeAsync(Guid id)
        {
            var response = await _httpClient.DeleteAsync($"DocumentType/{id}");
            return response.IsSuccessStatusCode;
        }
    }
}
