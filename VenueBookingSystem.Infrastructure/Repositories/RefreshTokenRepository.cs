using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Infrastructure.Repositories
{
    public class RefreshTokenRepository
        : IRefreshTokenRepository
    {
        private readonly ApplicationDbContext _context;

        public RefreshTokenRepository(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(
            RefreshToken refreshToken)
        {
            await _context.RefreshTokens
                .AddAsync(refreshToken);

            await _context.SaveChangesAsync();
        }

        public async Task<RefreshToken?> GetByTokenAsync(
            string token)
        {
            return await _context.RefreshTokens
                .Include(x => x.User)
                .ThenInclude(x => x.Role)
                .FirstOrDefaultAsync(
                    x => x.Token == token);
        }

        public async Task UpdateAsync(
            RefreshToken refreshToken)
        {
            _context.RefreshTokens.Update(refreshToken);

            await _context.SaveChangesAsync();
        }

        public async Task RevokeAsync(
            RefreshToken refreshToken)
        {
            var token =
                await _context.RefreshTokens
                    .FirstOrDefaultAsync(
                        x => x.Id == refreshToken.Id);


            if (token == null)
                return;


            token.RevokedAt =
                DateTime.UtcNow;


            await _context.SaveChangesAsync();
        }

        public async Task RevokeAllUserTokensAsync(
    Guid userId)
        {
            var tokens =
                await _context.RefreshTokens
                    .Where(x =>
                        x.UserId == userId &&
                        x.RevokedAt == null)
                    .ToListAsync();


            foreach (var token in tokens)
            {
                token.RevokedAt =
                    DateTime.UtcNow;
            }


            await _context.SaveChangesAsync();
        }
    }
}