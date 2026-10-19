namespace VenueBookingSystem.Application.Common.Settings
{
    public class EmailSettings
    {
        public string VerificationBaseUrl { get; set; } = string.Empty;

        public string PasswordResetBaseUrl { get; set; } = string.Empty;


        public string EmailVerifiedRedirectUrl { get; set; } = string.Empty;

        public string EmailVerificationFailedRedirectUrl { get; set; } = string.Empty;

        public string SmtpServer { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public string SenderEmail { get; set; } = "noreply@university.edu";
        public string SenderName { get; set; } = "AIS Venue Booking System";
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool EnableSsl { get; set; } = true;
        public bool AutoVerifyWhenSmtpNotConfigured { get; set; } = true;
    }
}