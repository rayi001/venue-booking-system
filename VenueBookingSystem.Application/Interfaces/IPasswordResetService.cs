using System;
using System.Threading.Tasks;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface IPasswordResetService
    {
        // User self-service

        Task RequestPasswordResetAsync(
            string email);


        Task<bool> ValidateResetTokenAsync(
            string token);


        Task ResetPasswordAsync(
            string token,
            string newPassword);



        // Admin reset

        Task<string> AdminResetPasswordAsync(
            Guid targetUserId,
            Guid adminUserId,
            string? notes = null);
    }
}