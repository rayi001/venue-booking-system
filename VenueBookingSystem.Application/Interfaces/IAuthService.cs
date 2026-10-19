using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface IAuthService
    {
        Task<User> RegisterAsync(
            string email,
            string password,
            string firstName,
            string lastName,
            string? role = null);


        Task<AuthenticationResult> LoginAsync(
            string email,
            string password);

        Task<AuthenticationResult> SsoLoginAsync(
            string provider,
            string email,
            string? firstName = null,
            string? lastName = null,
            string? idToken = null);


        Task<AuthenticationResult> RefreshTokenAsync(
            string refreshToken,
            string? ipAddress);


        Task LogoutAsync(
            string refreshToken);

        Task<User> GetCurrentUserAsync(
           Guid userId);

        Task ChangePasswordAsync(
            Guid userId,
            string currentPassword,
            string newPassword);
    }
}