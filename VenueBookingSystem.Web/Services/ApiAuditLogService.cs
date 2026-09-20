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
    public class ApiAuditLogService : IAuditLogService
    {
        private readonly HttpClient _httpClient;
        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiAuditLogService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task LogAsync(Guid? userId, string action, string ipAddress, string details)
        {
            // Web project audit logs are primarily handled by API controllers upon receiving requests.
            // Safe no-op or optional API endpoint trigger if needed.
            await Task.CompletedTask;
        }

        public async Task<List<AuditLogDto>> GetLogsAsync(int limit = 100)
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<AuditLogDto>>($"AuditLog?limit={limit}", _jsonOptions);
                return result ?? new List<AuditLogDto>();
            }
            catch
            {
                return new List<AuditLogDto>();
            }
        }
    }
}
