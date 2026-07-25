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
    }
}