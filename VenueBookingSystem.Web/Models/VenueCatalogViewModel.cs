using System.Collections.Generic;
using VenueBookingSystem.Application.Common.Models;

namespace VenueBookingSystem.Web.Models
{
    public class VenueCatalogViewModel
    {
        public List<VenueDto> Venues { get; set; } = new();
        public List<FeatureDto> Features { get; set; } = new();
        public string? SearchQuery { get; set; }
        public int? MinCapacity { get; set; }
        public string? RoomType { get; set; }
    }
}
