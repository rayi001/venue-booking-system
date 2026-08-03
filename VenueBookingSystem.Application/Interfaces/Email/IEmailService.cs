using System;
using System.Threading.Tasks;

namespace VenueBookingSystem.Application.Interfaces.Email
{
    public interface IEmailService
    {
        Task SendEmailVerificationAsync(
            string email,
            string firstName,
            string verificationToken);


        Task SendPasswordResetAsync(
            string email,
            string firstName,
            string resetToken);

        Task SendBookingConfirmationAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string bookingReference);

        Task SendBookingApprovedAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string bookingReference);

        Task SendBookingRejectedAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string reason);

        Task SendBookingCancelledAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string bookingReference);

        Task SendBookingUpdatedAsync(
            string email,
            string firstName,
            string venueName,
            DateTime oldStartTime,
            DateTime oldEndTime,
            DateTime newStartTime,
            DateTime newEndTime,
            string bookingReference);

        Task SendUpcomingBookingReminderAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string purpose);
    }
}