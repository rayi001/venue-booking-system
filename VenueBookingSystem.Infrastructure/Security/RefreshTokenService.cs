using Microsoft.Extensions.Options;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Common.Settings;

namespace VenueBookingSystem.Infrastructure.Security
{
    public class RefreshTokenService
        : IRefreshTokenService
    {
        private readonly IRefreshTokenRepository _repository;

        private readonly IJwtTokenService _jwtTokenService;

        private readonly JwtSettings _settings;

        public RefreshTokenService(
            IRefreshTokenRepository repository,
            IJwtTokenService jwtTokenService,
            IOptions<JwtSettings> settings)
        {
            _repository = repository;

            _jwtTokenService = jwtTokenService;

            _settings = settings.Value;
        }

        public async Task<RefreshToken> CreateRefreshTokenAsync(
            User user,
            string? ipAddress)
        {
            var refreshToken = new RefreshToken
            {
                Id = Guid.NewGuid(),

                UserId = user.Id,

                Token =
                    _jwtTokenService
                        .GenerateRefreshToken(),

                ExpiresAt =
    DateTime.UtcNow.AddDays(
        _settings.RefreshTokenExpiryDays <= 0
            ? 7
            : _settings.RefreshTokenExpiryDays),

                CreatedAt =
                    DateTime.UtcNow,

                CreatedByIp = ipAddress
            };

            await _repository.AddAsync(
                refreshToken);

            return refreshToken;
        }

        public async Task<RefreshToken?> GetRefreshTokenAsync(
            string token)
        {
            return await _repository
                .GetByTokenAsync(token);
        }

        public async Task RevokeRefreshTokenAsync(
            RefreshToken refreshToken)
        {
            await _repository
                .RevokeAsync(refreshToken);
        }

        public async Task RevokeAllUserTokensAsync(
            Guid userId)
        {
            await _repository
                .RevokeAllUserTokensAsync(userId);
        }
    }
}