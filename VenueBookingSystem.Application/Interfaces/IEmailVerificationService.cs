using System;
using System.Threading.Tasks;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface IEmailVerificationService
    {
        Task CreateVerificationTokenAsync(User user);

        Task<bool> VerifyEmailAsync(string token);

        Task ResendVerificationEmailAsync(User user);
    }
}