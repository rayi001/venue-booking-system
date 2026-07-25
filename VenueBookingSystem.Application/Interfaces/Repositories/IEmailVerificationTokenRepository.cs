using System;
using System.Threading.Tasks;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces.Repositories
{
    public interface IEmailVerificationTokenRepository
    {
        Task AddAsync(EmailVerificationToken token);

        Task<EmailVerificationToken?> GetByTokenAsync(string token);

        Task<EmailVerificationToken?> GetActiveTokenAsync(
            Guid userId);

        Task UpdateAsync(EmailVerificationToken token);

        Task DeleteExpiredTokensAsync();
    }
}