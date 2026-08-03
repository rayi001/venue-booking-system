using System;

namespace VenueBookingSystem.Domain.Entities
{
    public class Booking
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid UserId { get; set; }
        public User User { get; set; } = null!;

        public Guid VenueId { get; set; }
        public Venue Venue { get; set; } = null!;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public string Purpose { get; set; } = string.Empty;

        public string DocumentType { get; set; } = "Academic Lecture"; // Academic Lecture, Lab Session, Exam, Conference, Seminar, Meeting, Special Event, Other

        public string? DocumentUrl { get; set; } // Attached document file URL (PDF, Word, image)

        public string Status { get; set; } = "Confirmed"; // Confirmed, Cancelled, Rejected

        public string RequiredFeatures { get; set; } = string.Empty; // Comma separated feature names/IDs required

        public bool IsRecurring { get; set; } = false;

        public string? RecurringGroupId { get; set; }

        public bool IsReminderSent { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
    }
}
