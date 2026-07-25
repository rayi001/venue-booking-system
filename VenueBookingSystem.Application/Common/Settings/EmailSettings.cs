namespace VenueBookingSystem.Application.Common.Settings
{
    public class EmailSettings
    {
        public string VerificationBaseUrl { get; set; } = string.Empty;

        public string PasswordResetBaseUrl { get; set; } = string.Empty;


        public string EmailVerifiedRedirectUrl { get; set; } = string.Empty;

        public string EmailVerificationFailedRedirectUrl { get; set; } = string.Empty;
    }
}