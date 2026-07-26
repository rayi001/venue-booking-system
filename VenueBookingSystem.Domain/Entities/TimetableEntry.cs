using System;

namespace VenueBookingSystem.Domain.Entities
{
    public class TimetableEntry
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid VenueId { get; set; }
        public Venue Venue { get; set; } = null!;

        public DayOfWeek DayOfWeek { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public string CourseCode { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string LecturerName { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
