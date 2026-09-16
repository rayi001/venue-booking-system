using System;
using System.Collections.Generic;

namespace VenueBookingSystem.Application.Common.Models
{
    public class DailyVenueAvailabilityDto
    {
        public Guid VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string VenueCode { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public bool IsUnderMaintenance { get; set; }
        public string? CoverImageUrl { get; set; }
        public DateTime Date { get; set; }
        public int TotalSlots { get; set; }
        public int AvailableSlots { get; set; }
        public double AvailabilityPercentage { get; set; }
        public List<HourlySlotDto> HourlySlots { get; set; } = new List<HourlySlotDto>();
    }

    public class HourlySlotDto
    {
        public string SlotLabel { get; set; } = string.Empty; // e.g. "08:00 - 09:00"
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsAvailable { get; set; }
        public string StatusReason { get; set; } = "Available"; // "Available", "Booked", "Timetable", "Maintenance"
        public string? BookedBy { get; set; }
    }

    public class DailyAvailabilityResult
    {
        public DateTime Date { get; set; }
        public bool IsCacheHit { get; set; }
        public DateTime CachedAt { get; set; }
        public List<DailyVenueAvailabilityDto> Venues { get; set; } = new List<DailyVenueAvailabilityDto>();
    }
}
