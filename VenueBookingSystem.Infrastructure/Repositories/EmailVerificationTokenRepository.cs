using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Infrastructure.Repositories
{
    public class EmailVerificationTokenRepository : IEmailVerificationTokenRepository
    {
        private readonly ApplicationDbContext _context;

        public EmailVerificationTokenRepository(ApplicationDbContext context)
        {
            _context = context;
        }


        public async Task AddAsync(EmailVerificationToken token)
        {
            await _context.EmailVerificationTokens.AddAsync(token);

            await _context.SaveChangesAsync();
        }


        public async Task<EmailVerificationToken?> GetByTokenAsync(string token)
        {
            return await _context.EmailVerificationTokens
                .Include(e => e.User)
                .ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(e => e.Token == token);
        }


        public async Task<EmailVerificationToken?> GetActiveTokenAsync(Guid userId)
        {
            return await _context.EmailVerificationTokens
                .Where(e =>
                    e.UserId == userId &&
                    e.UsedAt == null &&
                    e.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(e => e.CreatedAt)
                .FirstOrDefaultAsync();
        }


        public async Task UpdateAsync(EmailVerificationToken token)
        {
            _context.EmailVerificationTokens.Update(token);

            await _context.SaveChangesAsync();
        }


        public async Task DeleteExpiredTokensAsync()
        {
            var expiredTokens = await _context.EmailVerificationTokens
                .Where(e =>
                    e.UsedAt == null &&
                    e.ExpiresAt <= DateTime.UtcNow)
                .ToListAsync();


            if (!expiredTokens.Any())
            {
                return;
            }


            _context.EmailVerificationTokens.RemoveRange(expiredTokens);

            await _context.SaveChangesAsync();
        }
    }
}