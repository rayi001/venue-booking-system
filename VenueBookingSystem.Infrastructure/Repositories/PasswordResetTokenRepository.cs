using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Infrastructure.Repositories
{
    public class PasswordResetTokenRepository
        : IPasswordResetTokenRepository
    {
        private readonly ApplicationDbContext _context;

        public PasswordResetTokenRepository(
            ApplicationDbContext context)
        {
            _context = context;
        }


        public async Task AddAsync(PasswordResetToken token)
        {
            await _context.PasswordResetTokens.AddAsync(token);

            await _context.SaveChangesAsync();
        }


        public async Task<PasswordResetToken?> GetByTokenAsync(
       string token)
        {
            return await _context.PasswordResetTokens
                .Include(p => p.User)
                .ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(p => p.Token == token.Trim());
        }


        public async Task<PasswordResetToken?> GetActiveTokenAsync(
            Guid userId)
        {
            return await _context.PasswordResetTokens
                .Where(p =>
                    p.UserId == userId &&
                    p.UsedAt == null &&
                    p.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(p => p.CreatedAt)
                .FirstOrDefaultAsync();
        }


        public async Task UpdateAsync(
            PasswordResetToken token)
        {
            _context.PasswordResetTokens.Update(token);

            await _context.SaveChangesAsync();
        }


        public async Task DeleteExpiredTokensAsync()
        {
            var expiredTokens =
                await _context.PasswordResetTokens
                    .Where(p =>
                        p.UsedAt == null &&
                        p.ExpiresAt <= DateTime.UtcNow)
                    .ToListAsync();


            if (!expiredTokens.Any())
            {
                return;
            }


            _context.PasswordResetTokens.RemoveRange(expiredTokens);

            await _context.SaveChangesAsync();
        }
    }
}