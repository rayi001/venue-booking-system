using System;

namespace VenueBookingSystem.Domain.Entities
{
    public class TimetableImportRequest
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid LecturerId { get; set; }
        public User Lecturer { get; set; } = null!;

        public string RequestType { get; set; } = "Document"; // "Document" or "OriginalSemester"
        public string FileName { get; set; } = string.Empty;
        public string? RawDocumentData { get; set; } // Base64 or raw string if document uploaded

        public string Status { get; set; } = "Pending"; // "Pending", "Approved", "Rejected"
        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ProcessedAt { get; set; }
        public Guid? ProcessedByAdminId { get; set; }
        public User? ProcessedByAdmin { get; set; }

        public string? AdminNotes { get; set; }
        public int ImportedRows { get; set; }
        public int GeneratedBookings { get; set; }
    }
}
