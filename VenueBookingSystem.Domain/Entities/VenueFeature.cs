using System;

namespace VenueBookingSystem.Domain.Entities
{
    public class VenueFeature
    {
        public Guid VenueId { get; set; }
        public Venue Venue { get; set; } = null!;

        public Guid FeatureId { get; set; }
        public Feature Feature { get; set; } = null!;
    }
}
