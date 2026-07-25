using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VenueBookingSystem.Application.Common.Settings;
using VenueBookingSystem.Application.Interfaces.Email;

namespace VenueBookingSystem.Infrastructure.Email
{
    public class EmailService : IEmailService
    {
        private readonly ILogger<EmailService> _logger;
        private readonly EmailSettings _settings;


        public EmailService(
            ILogger<EmailService> logger,
            IOptions<EmailSettings> settings)
        {
            _logger = logger;
            _settings = settings.Value;
        }



        public Task SendEmailVerificationAsync(
            string email,
            string firstName,
            string verificationToken)
        {
            var verificationUrl =
                $"{_settings.VerificationBaseUrl}?token={verificationToken}";


            _logger.LogInformation(
                """
                ============================================
                EMAIL VERIFICATION
                ============================================

                Recipient: {Email}

                Hello {FirstName},

                Please verify your email by visiting:

                {VerificationUrl}

                ============================================
                """,
                email,
                firstName,
                verificationUrl);


            return Task.CompletedTask;
        }




        public Task SendPasswordResetAsync(
            string email,
            string firstName,
            string resetToken)
        {
            var resetUrl =
                $"{_settings.PasswordResetBaseUrl}?token={resetToken}";


            _logger.LogInformation(
                """
                ============================================
                PASSWORD RESET
                ============================================

                Recipient: {Email}

                Hello {FirstName},

                You requested a password reset.

                Reset your password using:

                {ResetUrl}

                This link expires in 1 hour.

                ============================================
                """,
                email,
                firstName,
                resetUrl);


            return Task.CompletedTask;
        }
    }
}