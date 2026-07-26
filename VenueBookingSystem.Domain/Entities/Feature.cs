using System;
using System.Collections.Generic;

namespace VenueBookingSystem.Domain.Entities
{
    public class Feature
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        // Navigation property
        public ICollection<VenueFeature> VenueFeatures { get; set; } = new List<VenueFeature>();
    }
}
