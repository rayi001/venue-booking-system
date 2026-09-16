using System;
using System.Collections.Generic;

namespace VenueBookingSystem.Application.Common.Models
{
    public class BookingDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string UserEmail { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public Guid VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string VenueCode { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string? VenueImageUrl { get; set; }
        public List<string> VenueImageUrls { get; set; } = new List<string>();
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public string DocumentType { get; set; } = "Academic Lecture";
        public string? DocumentUrl { get; set; }
        public string Status { get; set; } = string.Empty;
        public string RequiredFeatures { get; set; } = string.Empty;
        public bool IsReminderSent { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateBookingRequest
    {
        public Guid VenueId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public string DocumentType { get; set; } = "Academic Lecture";
        public string? DocumentUrl { get; set; }
        public List<Guid>? RequiredFeatureIds { get; set; }
    }

    public class CheckAvailabilityRequest
    {
        public Guid VenueId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public List<Guid>? RequiredFeatureIds { get; set; }
    }

    public class CheckAvailabilityResponse
    {
        public bool IsAvailable { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? ConflictType { get; set; } // "Booking", "Timetable", "Maintenance", "Features"
    }

    public class BookingStatisticsDto
    {
        public int TotalBookings { get; set; }
        public int PendingBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int CancelledBookings { get; set; }
        public int ActiveVenues { get; set; }
        public List<TopBookedVenueDto> TopVenues { get; set; } = new List<TopBookedVenueDto>();
    }

    public class TopBookedVenueDto
    {
        public string VenueName { get; set; } = string.Empty;
        public int BookingCount { get; set; }
    }

    public class UtilizationReportDto
    {
        public double OverallAverageUtilizationPercentage { get; set; }
        public string BusiestPeakHour { get; set; } = string.Empty;
        public double OverallCancellationRatePercentage { get; set; }
        public List<VenueUtilizationDto> RoomUtilization { get; set; } = new();
        public List<PeakHourDto> PeakHours { get; set; } = new();
        public CancellationStatsDto CancellationStats { get; set; } = new();
    }

    public class VenueUtilizationDto
    {
        public Guid VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string VenueCode { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public int TotalBookings { get; set; }
        public double TotalHoursBooked { get; set; }
        public double UtilizationPercentage { get; set; }
    }

    public class PeakHourDto
    {
        public string HourSlot { get; set; } = string.Empty;
        public int BookingCount { get; set; }
        public double PercentageOfTotalBookings { get; set; }
    }

    public class CancellationStatsDto
    {
        public int TotalBookings { get; set; }
        public int ConfirmedCount { get; set; }
        public int CancelledCount { get; set; }
        public int PendingCount { get; set; }
        public double CancellationRatePercentage { get; set; }
    }

    public class UpdateBookingRequest
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public string DocumentType { get; set; } = "Academic Lecture";
        public List<Guid>? RequiredFeatureIds { get; set; }
    }

    public class ApproveBookingRequest
    {
        public string? Notes { get; set; }
    }

    public class RejectBookingRequest
    {
        public string Reason { get; set; } = string.Empty;
    }

    public class CreateRecurringBookingRequest
    {
        public Guid VenueId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public DayOfWeek DayOfWeek { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public string DocumentType { get; set; } = "Academic Lecture";
        public List<Guid>? RequiredFeatureIds { get; set; }
    }

    public class RecurringBookingResultDto
    {
        public string RecurringGroupId { get; set; } = string.Empty;
        public int TotalBookingsCreated { get; set; }
        public List<BookingDto> Bookings { get; set; } = new();
        public List<string> SkippedDates { get; set; } = new();
    }
}
