using System;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;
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

        public Task SendBookingConfirmationAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string bookingReference)
        {
            _logger.LogInformation(
                """
                ============================================
                BOOKING CONFIRMATION
                ============================================

                Recipient: {Email}

                Hello {FirstName},

                Your booking has been confirmed!

                Booking Reference: {BookingReference}
                Venue: {VenueName}
                Start: {StartTime}
                End: {EndTime}

                Thank you for using our venue booking system.

                ============================================
                """,
                email,
                firstName,
                bookingReference,
                venueName,
                startTime.ToString("f"),
                endTime.ToString("f"));

            return Task.CompletedTask;
        }

        public Task SendBookingApprovedAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string bookingReference)
        {
            _logger.LogInformation(
                """
                ============================================
                BOOKING APPROVED
                ============================================

                Recipient: {Email}

                Hello {FirstName},

                Great news! Your booking has been approved by an administrator.

                Booking Reference: {BookingReference}
                Venue: {VenueName}
                Start: {StartTime}
                End: {EndTime}

                Your booking is now confirmed.

                ============================================
                """,
                email,
                firstName,
                bookingReference,
                venueName,
                startTime.ToString("f"),
                endTime.ToString("f"));

            return Task.CompletedTask;
        }

        public Task SendBookingRejectedAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string reason)
        {
            _logger.LogInformation(
                """
                ============================================
                BOOKING REJECTED
                ============================================

                Recipient: {Email}

                Hello {FirstName},

                Unfortunately, your booking request has been rejected.

                Venue: {VenueName}
                Requested Time: {StartTime} - {EndTime}

                Reason: {Reason}

                You may submit a new booking request if needed.

                ============================================
                """,
                email,
                firstName,
                venueName,
                startTime.ToString("f"),
                endTime.ToString("f"),
                reason);

            return Task.CompletedTask;
        }

        public Task SendBookingCancelledAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string bookingReference)
        {
            _logger.LogInformation(
                """
                ============================================
                BOOKING CANCELLED
                ============================================

                Recipient: {Email}

                Hello {FirstName},

                Your booking has been cancelled.

                Booking Reference: {BookingReference}
                Venue: {VenueName}
                Original Time: {StartTime} - {EndTime}

                The venue is now available for others to book.

                ============================================
                """,
                email,
                firstName,
                bookingReference,
                venueName,
                startTime.ToString("f"),
                endTime.ToString("f"));

            return Task.CompletedTask;
        }

        public Task SendBookingUpdatedAsync(
            string email,
            string firstName,
            string venueName,
            DateTime oldStartTime,
            DateTime oldEndTime,
            DateTime newStartTime,
            DateTime newEndTime,
            string bookingReference)
        {
            _logger.LogInformation(
                """
                ============================================
                BOOKING UPDATED
                ============================================

                Recipient: {Email}

                Hello {FirstName},

                Your booking has been updated.

                Booking Reference: {BookingReference}
                Venue: {VenueName}

                Previous Time: {OldStartTime} - {OldEndTime}
                New Time: {NewStartTime} - {NewEndTime}

                ============================================
                """,
                email,
                firstName,
                bookingReference,
                venueName,
                oldStartTime.ToString("f"),
                oldEndTime.ToString("f"),
                newStartTime.ToString("f"),
                newEndTime.ToString("f"));

            return Task.CompletedTask;
        }

        public async Task SendUpcomingBookingReminderAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string purpose)
        {
            _logger.LogInformation(
                """
                ============================================
                UPCOMING BOOKING REMINDER (24h Notice)
                ============================================

                Recipient: {Email}

                Hello {FirstName},

                This is a friendly reminder for your upcoming room booking starting in 24 hours.

                Venue: {VenueName}
                Date & Time: {StartTime} - {EndTime}
                Purpose: {Purpose}

                ============================================
                """,
                email,
                firstName,
                venueName,
                startTime.ToString("f"),
                endTime.ToString("f"),
                purpose);

            var subject = $"⏰ Upcoming Room Booking Reminder: {venueName} at {startTime.ToString("g")}";
            var bodyHtml = $"""
                <div style="font-family: Arial, sans-serif; padding: 20px; color: #333; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px;">
                    <h2 style="color: #4f46e5;">⏰ Upcoming Booking Reminder</h2>
                    <p>Hello <strong>{firstName}</strong>,</p>
                    <p>This is a reminder that your room reservation is scheduled to start in <strong>24 hours</strong>:</p>
                    <div style="background: #f8fafc; border-left: 4px solid #4f46e5; padding: 15px; margin: 15px 0; border-radius: 4px;">
                        <p style="margin: 4px 0;"><strong>Room:</strong> {venueName}</p>
                        <p style="margin: 4px 0;"><strong>Start Time:</strong> {startTime.ToString("f")}</p>
                        <p style="margin: 4px 0;"><strong>End Time:</strong> {endTime.ToString("f")}</p>
                        <p style="margin: 4px 0;"><strong>Purpose:</strong> {purpose}</p>
                    </div>
                    <p>If your plans have changed, please log into the Venue Booking System to reallocate or cancel your room reservation so others may use the space.</p>
                    <hr style="border: none; border-top: 1px solid #e2e8f0; margin: 20px 0;" />
                    <p style="color: #64748b; font-size: 12px;">AIS Venue Booking System — Automated Reminder Service</p>
                </div>
                """;

            await SendSmtpEmailAsync(email, subject, bodyHtml);
        }

        private async Task SendSmtpEmailAsync(string toEmail, string subject, string bodyHtml)
        {
            if (string.IsNullOrWhiteSpace(_settings.SmtpServer) || string.IsNullOrWhiteSpace(_settings.Username))
            {
                _logger.LogWarning("SMTP credentials not configured in appsettings.json. Email logged to system output.");
                return;
            }

            try
            {
                using var mail = new System.Net.Mail.MailMessage();
                mail.From = new System.Net.Mail.MailAddress(_settings.SenderEmail, _settings.SenderName);
                mail.To.Add(toEmail);
                mail.Subject = subject;
                mail.Body = bodyHtml;
                mail.IsBodyHtml = true;

                using var smtp = new System.Net.Mail.SmtpClient(_settings.SmtpServer, _settings.SmtpPort);
                smtp.Credentials = new System.Net.NetworkCredential(_settings.Username, _settings.Password);
                smtp.EnableSsl = _settings.EnableSsl;

                await smtp.SendMailAsync(mail);
                _logger.LogInformation("SMTP email sent successfully to {ToEmail}", toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send SMTP email to {ToEmail}", toEmail);
            }
        }
    }
}