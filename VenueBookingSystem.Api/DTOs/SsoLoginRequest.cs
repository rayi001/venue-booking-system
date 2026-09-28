namespace VenueBookingSystem.Api.DTOs
{
    public class SsoLoginRequest
    {
        public string Provider { get; set; } = "Microsoft";
        public string IdToken { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
    }
}
