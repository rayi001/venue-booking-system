using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Web.Services
{
    public class ApiUserService : IUserService
    {
        private readonly HttpClient _httpClient;
        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiUserService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        private class UserDto
        {
            public Guid Id { get; set; }
            public string Email { get; set; } = string.Empty;
            public string FirstName { get; set; } = string.Empty;
            public string LastName { get; set; } = string.Empty;
            public int RoleId { get; set; }
            public string RoleName { get; set; } = string.Empty;
            public bool IsActive { get; set; }
            public bool IsEmailVerified { get; set; }
            public string? ProfileImageUrl { get; set; }
        }

        private static User MapUserDtoToUser(UserDto dto)
        {
            return new User
            {
                Id = dto.Id,
                Email = dto.Email,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                RoleId = dto.RoleId,
                Role = new Role { Id = dto.RoleId, Name = string.IsNullOrEmpty(dto.RoleName) ? (dto.RoleId == 1 ? "Administrator" : "Lecturer") : dto.RoleName },
                IsActive = dto.IsActive,
                IsEmailVerified = dto.IsEmailVerified,
                ProfileImageUrl = dto.ProfileImageUrl
            };
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            try
            {
                var dtos = await _httpClient.GetFromJsonAsync<List<UserDto>>("user", _jsonOptions);
                if (dtos == null) return new List<User>();
                return dtos.Select(MapUserDtoToUser).ToList();
            }
            catch
            {
                return new List<User>();
            }
        }

        public async Task<User> GetUserByIdAsync(Guid userId)
        {
            var dto = await _httpClient.GetFromJsonAsync<UserDto>($"user/{userId}", _jsonOptions);
            return dto != null ? MapUserDtoToUser(dto) : throw new KeyNotFoundException($"User {userId} not found.");
        }

        public async Task<User> UpdateUserAsync(Guid userId, string firstName, string lastName, string email)
        {
            var response = await _httpClient.PutAsJsonAsync($"user/{userId}", new { FirstName = firstName, LastName = lastName, Email = email });
            response.EnsureSuccessStatusCode();
            var dto = await response.Content.ReadFromJsonAsync<UserDto>(_jsonOptions);
            return dto != null ? MapUserDtoToUser(dto) : throw new InvalidOperationException("Failed to update user.");
        }

        public async Task<User> UpdateProfileAsync(Guid userId, string firstName, string lastName, string email, string? profileImageUrl)
        {
            var response = await _httpClient.PutAsJsonAsync("user/profile", new { FirstName = firstName, LastName = lastName, Email = email, ProfileImageUrl = profileImageUrl });
            response.EnsureSuccessStatusCode();
            var dto = await response.Content.ReadFromJsonAsync<UserDto>(_jsonOptions);
            return dto != null ? MapUserDtoToUser(dto) : throw new InvalidOperationException("Failed to update profile.");
        }

        public async Task<User> UpdateUserRoleAsync(Guid userId, int roleId)
        {
            var response = await _httpClient.PutAsJsonAsync($"user/{userId}/role", new { RoleId = roleId });
            response.EnsureSuccessStatusCode();
            var dto = await response.Content.ReadFromJsonAsync<UserDto>(_jsonOptions);
            return dto != null ? MapUserDtoToUser(dto) : throw new InvalidOperationException("Failed to update user role.");
        }

        public async Task<User> UpdateUserStatusAsync(Guid userId, bool isActive)
        {
            var response = await _httpClient.PutAsJsonAsync($"user/{userId}/status", new { IsActive = isActive });
            response.EnsureSuccessStatusCode();
            var dto = await response.Content.ReadFromJsonAsync<UserDto>(_jsonOptions);
            return dto != null ? MapUserDtoToUser(dto) : throw new InvalidOperationException("Failed to update user status.");
        }

        public async Task DeactivateUserAsync(Guid userId)
        {
            await UpdateUserStatusAsync(userId, false);
        }

        public async Task DeleteUserAsync(Guid userId)
        {
            var response = await _httpClient.DeleteAsync($"user/{userId}");
            response.EnsureSuccessStatusCode();
        }

        public async Task<User> VerifyUserEmailAsync(Guid userId, Guid? adminUserId = null)
        {
            var response = await _httpClient.PostAsync($"user/{userId}/verify-email", null);
            response.EnsureSuccessStatusCode();
            var dto = await response.Content.ReadFromJsonAsync<UserDto>(_jsonOptions);
            return dto != null ? MapUserDtoToUser(dto) : throw new InvalidOperationException("Failed to verify user email.");
        }
    }
}
