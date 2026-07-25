using System;

namespace VenueBookingSystem.Domain.Entities
{
    public class PasswordResetHistory
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        public User User { get; set; } = null!;


        // Administrator who performed the reset
        // NULL if user reset their own password
        public Guid? ResetBy { get; set; }

        public User? ResetByUser { get; set; }


        public string ResetMethod { get; set; } = string.Empty;


        public bool TemporaryPasswordIssued { get; set; }


        public bool MustChangePassword { get; set; }


        public DateTime ResetAt { get; set; } = DateTime.UtcNow;


        public string? Notes { get; set; }
    }
}