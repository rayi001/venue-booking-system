using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces.Security
{
    public interface IRefreshTokenService
    {
        Task<RefreshToken> CreateRefreshTokenAsync(
            User user,
            string? ipAddress);


        Task<RefreshToken?> GetRefreshTokenAsync(
            string token);


        Task RevokeRefreshTokenAsync(
            RefreshToken refreshToken);

        Task RevokeAllUserTokensAsync(
            Guid userId);
    }
}