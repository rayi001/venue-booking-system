using System;

namespace VenueBookingSystem.Application.Common.Models
{
    public class TimetableEntryDto
    {
        public Guid Id { get; set; }
        public Guid VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string DayOfWeek { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string LecturerName { get; set; } = string.Empty;
    }

    public class UploadTimetableResultDto
    {
        public int TotalRows { get; set; }
        public int ImportedRows { get; set; }
        public int GeneratedBookings { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }

    public class TimetableExportResultDto
    {
        public byte[] Content { get; set; } = Array.Empty<byte>();
        public string ContentType { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
    }

    public class TimetableImportRequestDto
    {
        public Guid Id { get; set; }
        public Guid LecturerId { get; set; }
        public string LecturerName { get; set; } = string.Empty;
        public string LecturerEmail { get; set; } = string.Empty;
        public string RequestType { get; set; } = "Document";
        public string FileName { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public DateTime RequestedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public string? ProcessedByAdminName { get; set; }
        public string? AdminNotes { get; set; }
        public int ImportedRows { get; set; }
        public int GeneratedBookings { get; set; }
    }
}
