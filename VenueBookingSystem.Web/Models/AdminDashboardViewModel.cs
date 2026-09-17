using System.Collections.Generic;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Web.Models
{
    public class AdminDashboardViewModel
    {
        public List<User> Users { get; set; } = new();
        public List<DocumentTypeDto> DocumentTypes { get; set; } = new();
        public List<VenueDto> Venues { get; set; } = new();
        public List<BookingDto> AllBookings { get; set; } = new();
        public List<BookingDto> PendingBookings { get; set; } = new();
        public List<AuditLogDto> AuditLogs { get; set; } = new();
        public BookingStatisticsDto? Stats { get; set; }
        public UtilizationReportDto? UtilizationReport { get; set; }
    }
}
