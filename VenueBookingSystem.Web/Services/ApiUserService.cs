using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Web.Services
{
    public class ApiUserService : IUserService
    {
        private readonly HttpClient _httpClient;

        public ApiUserService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<User>>("api/user/all");
                return result ?? new List<User>();
            }
            catch
            {
                return new List<User>();
            }
        }

        public async Task<User> GetUserByIdAsync(Guid userId)
        {
            var user = await _httpClient.GetFromJsonAsync<User>($"api/user/{userId}");
            return user ?? new User();
        }

        public async Task<User> UpdateUserAsync(Guid userId, string firstName, string lastName, string email)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/user/{userId}", new { firstName, lastName, email });
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<User>())!;
        }

        public async Task<User> UpdateProfileAsync(Guid userId, string firstName, string lastName, string email, string? profileImageUrl)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/user/{userId}/profile", new { firstName, lastName, email, profileImageUrl });
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<User>())!;
        }

        public async Task<User> UpdateUserRoleAsync(Guid userId, int roleId)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/user/{userId}/role", new { roleId });
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<User>())!;
        }

        public async Task<User> UpdateUserStatusAsync(Guid userId, bool isActive)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/user/{userId}/status", new { isActive });
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<User>())!;
        }

        public async Task DeactivateUserAsync(Guid userId)
        {
            await _httpClient.PostAsync($"api/user/{userId}/deactivate", null);
        }

        public async Task DeleteUserAsync(Guid userId)
        {
            await _httpClient.DeleteAsync($"api/user/{userId}");
        }

        public async Task<User> VerifyUserEmailAsync(Guid userId, Guid? adminUserId = null)
        {
            var response = await _httpClient.PostAsync($"api/user/{userId}/verify-email", null);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<User>())!;
        }
    }
}
