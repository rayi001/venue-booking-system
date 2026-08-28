using System.Collections.Generic;
using VenueBookingSystem.Application.Common.Models;

namespace VenueBookingSystem.Web.Models
{
    public class HomeViewModel
    {
        public List<VenueDto> FeaturedVenues { get; set; } = new();
        public int TotalVenues { get; set; }
        public int TotalBookings { get; set; }
        public string Title { get; set; } = "AIS Venue Booking System";
    }
}
