using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;

namespace VenueBookingSystem.Web.Services
{
    public class ApiAuditLogService : IAuditLogService
    {
        private readonly HttpClient _httpClient;

        public ApiAuditLogService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task LogAsync(Guid? userId, string action, string ipAddress, string details)
        {
            try
            {
                await _httpClient.PostAsJsonAsync("api/AuditLog", new { userId, action, ipAddress, details });
            }
            catch { }
        }

        public async Task<List<AuditLogDto>> GetLogsAsync(int limit = 100)
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<AuditLogDto>>($"api/AuditLog?limit={limit}");
                return result ?? new List<AuditLogDto>();
            }
            catch
            {
                return new List<AuditLogDto>();
            }
        }
    }
}
