using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces.Repositories
{
    public interface IRefreshTokenRepository
    {
        Task AddAsync(
            RefreshToken refreshToken);

        Task<RefreshToken?> GetByTokenAsync(
            string token);

        Task UpdateAsync(
            RefreshToken refreshToken);

        Task RevokeAsync(
            RefreshToken refreshToken);

        Task RevokeAllUserTokensAsync(
            Guid userId);
    }
}