using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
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

        public async Task SendEmailVerificationAsync(
            string email,
            string firstName,
            string verificationToken)
        {
            var verificationUrl =
                $"{_settings.VerificationBaseUrl}?token={Uri.EscapeDataString(verificationToken)}";

            _logger.LogInformation(
                "============================================================" + Environment.NewLine +
                "📧 EMAIL VERIFICATION GENERATED FOR {Email}:" + Environment.NewLine +
                "🔗 VERIFICATION LINK: {VerificationUrl}" + Environment.NewLine +
                "============================================================",
                email,
                verificationUrl);

            var subject = "Verify your email address";
            var bodyHtml = $"""
                <div style="font-family: Arial, sans-serif; padding: 20px; color: #333; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px;">
                    <h2 style="color: #4f46e5;">Verify your email address</h2>
                    <p>Hello <strong>{firstName}</strong>,</p>
                    <p>Please verify your email address by clicking the link below:</p>
                    <p><a href="{verificationUrl}" style="display: inline-block; background: #4f46e5; color: #fff; text-decoration: none; padding: 10px 16px; border-radius: 6px;">Verify Email</a></p>
                    <p>If the button does not work, copy and paste this URL into your browser:</p>
                    <p><a href="{verificationUrl}">{verificationUrl}</a></p>
                    <p style="color: #64748b; font-size: 12px;">If you did not create this account, ignore this email.</p>
                </div>
                """;

            await SendSmtpEmailAsync(email, subject, bodyHtml);
        }

        public async Task SendPasswordResetAsync(
            string email,
            string firstName,
            string resetToken)
        {
            var resetUrl =
                $"{_settings.PasswordResetBaseUrl}?token={Uri.EscapeDataString(resetToken)}";

            _logger.LogInformation(
                "Sending password reset email to {Email}",
                email);

            var subject = "Password reset request";
            var bodyHtml = $"""
                <div style="font-family: Arial, sans-serif; padding: 20px; color: #333; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px;">
                    <h2 style="color: #4f46e5;">Password reset request</h2>
                    <p>Hello <strong>{firstName}</strong>,</p>
                    <p>You requested a password reset. Use the link below to continue:</p>
                    <p><a href="{resetUrl}" style="display: inline-block; background: #4f46e5; color: #fff; text-decoration: none; padding: 10px 16px; border-radius: 6px;">Reset Password</a></p>
                    <p>If the button does not work, copy and paste this URL into your browser:</p>
                    <p><a href="{resetUrl}">{resetUrl}</a></p>
                    <p style="color: #64748b; font-size: 12px;">This link expires in 1 hour.</p>
                </div>
                """;

            await SendSmtpEmailAsync(email, subject, bodyHtml);
        }

        public async Task SendBookingConfirmationAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string bookingReference)
        {
            var subject = $"Booking confirmed: {venueName}";
            var bodyHtml = BuildBookingEmailHtml(
                "Booking confirmed",
                firstName,
                $"Your booking has been confirmed.\nReference: {bookingReference}",
                venueName,
                startTime,
                endTime,
                bookingReference);

            await SendSmtpEmailAsync(email, subject, bodyHtml);
        }

        public async Task SendBookingApprovedAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string bookingReference)
        {
            var subject = $"Booking approved: {venueName}";
            var bodyHtml = BuildBookingEmailHtml(
                "Booking approved",
                firstName,
                $"Your booking has been approved.\nReference: {bookingReference}",
                venueName,
                startTime,
                endTime,
                bookingReference);

            await SendSmtpEmailAsync(email, subject, bodyHtml);
        }

        public async Task SendBookingRejectedAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string reason)
        {
            var subject = $"Booking rejected: {venueName}";
            var bodyHtml = $"""
                <div style="font-family: Arial, sans-serif; padding: 20px; color: #333; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px;">
                    <h2 style="color: #b91c1c;">Booking rejected</h2>
                    <p>Hello <strong>{firstName}</strong>,</p>
                    <p>Unfortunately, your booking request has been rejected.</p>
                    <div style="background: #fef2f2; border-left: 4px solid #dc2626; padding: 15px; margin: 15px 0; border-radius: 4px;">
                        <p style="margin: 4px 0;"><strong>Venue:</strong> {venueName}</p>
                        <p style="margin: 4px 0;"><strong>Requested Time:</strong> {startTime:f} - {endTime:f}</p>
                        <p style="margin: 4px 0;"><strong>Reason:</strong> {reason}</p>
                    </div>
                </div>
                """;

            await SendSmtpEmailAsync(email, subject, bodyHtml);
        }

        public async Task SendBookingCancelledAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string bookingReference)
        {
            var subject = $"Booking cancelled: {venueName}";
            var bodyHtml = BuildBookingEmailHtml(
                "Booking cancelled",
                firstName,
                $"Your booking has been cancelled.\nReference: {bookingReference}",
                venueName,
                startTime,
                endTime,
                bookingReference);

            await SendSmtpEmailAsync(email, subject, bodyHtml);
        }

        public async Task SendBookingUpdatedAsync(
            string email,
            string firstName,
            string venueName,
            DateTime oldStartTime,
            DateTime oldEndTime,
            DateTime newStartTime,
            DateTime newEndTime,
            string bookingReference)
        {
            var subject = $"Booking updated: {venueName}";
            var bodyHtml = $"""
                <div style="font-family: Arial, sans-serif; padding: 20px; color: #333; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px;">
                    <h2 style="color: #4f46e5;">Booking updated</h2>
                    <p>Hello <strong>{firstName}</strong>,</p>
                    <p>Your booking has been updated.</p>
                    <div style="background: #f8fafc; border-left: 4px solid #4f46e5; padding: 15px; margin: 15px 0; border-radius: 4px;">
                        <p style="margin: 4px 0;"><strong>Booking Reference:</strong> {bookingReference}</p>
                        <p style="margin: 4px 0;"><strong>Venue:</strong> {venueName}</p>
                        <p style="margin: 4px 0;"><strong>Previous Time:</strong> {oldStartTime:f} - {oldEndTime:f}</p>
                        <p style="margin: 4px 0;"><strong>New Time:</strong> {newStartTime:f} - {newEndTime:f}</p>
                    </div>
                </div>
                """;

            await SendSmtpEmailAsync(email, subject, bodyHtml);
        }

        public async Task SendUpcomingBookingReminderAsync(
            string email,
            string firstName,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string purpose)
        {
            var subject = $"Upcoming room booking reminder: {venueName}";
            var bodyHtml = $"""
                <div style="font-family: Arial, sans-serif; padding: 20px; color: #333; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px;">
                    <h2 style="color: #4f46e5;">⏰ Upcoming Booking Reminder</h2>
                    <p>Hello <strong>{firstName}</strong>,</p>
                    <p>This is a reminder that your room reservation is scheduled to start in <strong>24 hours</strong>:</p>
                    <div style="background: #f8fafc; border-left: 4px solid #4f46e5; padding: 15px; margin: 15px 0; border-radius: 4px;">
                        <p style="margin: 4px 0;"><strong>Room:</strong> {venueName}</p>
                        <p style="margin: 4px 0;"><strong>Start Time:</strong> {startTime:f}</p>
                        <p style="margin: 4px 0;"><strong>End Time:</strong> {endTime:f}</p>
                        <p style="margin: 4px 0;"><strong>Purpose:</strong> {purpose}</p>
                    </div>
                    <p>If your plans have changed, please log into the Venue Booking System to reallocate or cancel your room reservation so others may use the space.</p>
                    <hr style="border: none; border-top: 1px solid #e2e8f0; margin: 20px 0;" />
                    <p style="color: #64748b; font-size: 12px;">AIS Venue Booking System — Automated Reminder Service</p>
                </div>
                """;

            await SendSmtpEmailAsync(email, subject, bodyHtml);
        }

        private static string BuildBookingEmailHtml(
            string heading,
            string firstName,
            string intro,
            string venueName,
            DateTime startTime,
            DateTime endTime,
            string bookingReference)
        {
            return $"""
                <div style="font-family: Arial, sans-serif; padding: 20px; color: #333; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px;">
                    <h2 style="color: #4f46e5;">{heading}</h2>
                    <p>Hello <strong>{firstName}</strong>,</p>
                    <p>{intro.Replace("\n", "<br />")}</p>
                    <div style="background: #f8fafc; border-left: 4px solid #4f46e5; padding: 15px; margin: 15px 0; border-radius: 4px;">
                        <p style="margin: 4px 0;"><strong>Booking Reference:</strong> {bookingReference}</p>
                        <p style="margin: 4px 0;"><strong>Venue:</strong> {venueName}</p>
                        <p style="margin: 4px 0;"><strong>Start Time:</strong> {startTime:f}</p>
                        <p style="margin: 4px 0;"><strong>End Time:</strong> {endTime:f}</p>
                    </div>
                </div>
                """;
        }

        private void SaveEmailPreview(string toEmail, string subject, string bodyHtml)
        {
            try
            {
                var fullPageHtml = $$"""
                    <!DOCTYPE html>
                    <html lang="en">
                    <head>
                        <meta charset="UTF-8">
                        <meta name="viewport" content="width=device-width, initial-scale=1.0">
                        <title>{{WebUtility.HtmlEncode(subject)}}</title>
                        <style>
                            body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background: #0f172a; color: #f8fafc; padding: 24px; margin: 0; }
                            .header { background: #1e293b; padding: 18px 22px; border-radius: 8px 8px 0 0; border: 1px solid #334155; border-bottom: none; }
                            .body-card { background: #ffffff; color: #1e293b; padding: 24px; border-radius: 0 0 8px 8px; border: 1px solid #334155; }
                            .badge { display: inline-block; padding: 4px 10px; border-radius: 9999px; font-size: 12px; font-weight: 700; background: #2563eb; color: #ffffff; }
                        </style>
                    </head>
                    <body>
                        <div style="max-width: 680px; margin: 0 auto;">
                            <div class="header">
                                <span class="badge">OUTGOING SYSTEM EMAIL</span>
                                <h2 style="margin: 10px 0 6px 0; font-size: 1.25rem; color: #f1f5f9;">{{WebUtility.HtmlEncode(subject)}}</h2>
                                <div style="font-size: 0.85rem; color: #94a3b8; line-height: 1.4;">
                                    <b>To:</b> {{WebUtility.HtmlEncode(toEmail)}}<br>
                                    <b>Time:</b> {{DateTime.Now:yyyy-MM-dd HH:mm:ss}} (NZDT)
                                </div>
                            </div>
                            <div class="body-card">
                                {{bodyHtml}}
                            </div>
                        </div>
                    </body>
                    </html>
                    """;

                var targetDirs = new[]
                {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "sent-emails"),
                    Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "sent-emails"),
                    Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "VenueBookingSystem.Web", "wwwroot", "sent-emails")),
                    Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "VenueBookingSystem.Api", "wwwroot", "sent-emails")),
                    @"c:\xampp\htdocs\venue-booking-system\VenueBookingSystem.Web\wwwroot\sent-emails",
                    @"c:\xampp\htdocs\venue-booking-system\VenueBookingSystem.Api\wwwroot\sent-emails"
                };

                var safeFileName = string.Join("_", toEmail.Split(Path.GetInvalidFileNameChars()));

                foreach (var dir in targetDirs)
                {
                    try
                    {
                        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                        File.WriteAllText(Path.Combine(dir, "latest-verification.html"), fullPageHtml, Encoding.UTF8);
                        File.WriteAllText(Path.Combine(dir, $"{safeFileName}.html"), fullPageHtml, Encoding.UTF8);
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not save email preview to disk.");
            }
        }

        private async Task SendSmtpEmailAsync(string toEmail, string subject, string bodyHtml)
        {
            SaveEmailPreview(toEmail, subject, bodyHtml);

            if (string.IsNullOrWhiteSpace(_settings.SmtpServer))
            {
                _logger.LogInformation(
                    "SMTP is not configured. Email preview saved to wwwroot/sent-emails/latest-verification.html. Recipient: {ToEmail}, Subject: {Subject}",
                    toEmail,
                    subject);
                return;
            }

            try
            {
                using var mail = new MailMessage
                {
                    From = new MailAddress(_settings.SenderEmail, _settings.SenderName),
                    Subject = subject,
                    Body = bodyHtml,
                    IsBodyHtml = true,
                    SubjectEncoding = Encoding.UTF8,
                    BodyEncoding = Encoding.UTF8
                };

                mail.To.Add(toEmail);

                using var smtp = new SmtpClient(_settings.SmtpServer, _settings.SmtpPort)
                {
                    EnableSsl = _settings.EnableSsl,
                    UseDefaultCredentials = false
                };

                if (!string.IsNullOrWhiteSpace(_settings.Username))
                {
                    smtp.Credentials = new NetworkCredential(_settings.Username, _settings.Password);
                }

                await smtp.SendMailAsync(mail);
                _logger.LogInformation("Email sent successfully to {ToEmail} with subject {Subject}", toEmail, subject);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send SMTP email to {ToEmail} with subject {Subject}", toEmail, subject);
            }
        }
    }
}
