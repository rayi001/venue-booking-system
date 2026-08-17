using System.Collections.Generic;
using VenueBookingSystem.Application.Common.Models;

namespace VenueBookingSystem.Web.Models
{
    public class MyBookingsViewModel
    {
        public List<BookingDto> UserBookings { get; set; } = new();
        public List<DocumentTypeDto> DocumentTypes { get; set; } = new();
    }
}
