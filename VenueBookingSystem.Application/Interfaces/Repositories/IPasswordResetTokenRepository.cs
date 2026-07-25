using System;
using System.Threading.Tasks;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces.Repositories
{
    public interface IPasswordResetTokenRepository
    {
        Task AddAsync(PasswordResetToken token);

        Task<PasswordResetToken?> GetByTokenAsync(string token);

        Task<PasswordResetToken?> GetActiveTokenAsync(Guid userId);

        Task UpdateAsync(PasswordResetToken token);

        Task DeleteExpiredTokensAsync();
    }
}