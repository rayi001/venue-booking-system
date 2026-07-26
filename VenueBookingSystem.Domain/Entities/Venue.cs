using System;
using System.Collections.Generic;

namespace VenueBookingSystem.Domain.Entities
{
    public class Venue
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Name { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public int Capacity { get; set; }

        public string Type { get; set; } = "Lecture Room"; // Lecture Room, Computer Lab, Conference Room, Seminar Room, Hall, Auditorium, Meeting Room, Sports Hall

        public bool IsUnderMaintenance { get; set; } = false;

        public string ImageUrls { get; set; } = "[]"; // Stored as JSON array string, max 6 images per venue

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public ICollection<VenueFeature> VenueFeatures { get; set; } = new List<VenueFeature>();

        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

        public ICollection<TimetableEntry> TimetableEntries { get; set; } = new List<TimetableEntry>();
    }
}
