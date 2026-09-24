using System;
using System.Collections.Generic;

namespace VenueBookingSystem.Application.Common.Models
{
    public class VenueDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public string Type { get; set; } = string.Empty;
        public bool IsUnderMaintenance { get; set; }
        public List<string> ImageUrls { get; set; } = new List<string>();
        public List<FeatureDto> Features { get; set; } = new List<FeatureDto>();
    }

    public class FeatureDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class CreateVenueRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public string Type { get; set; } = "Lecture Room";
        public List<string>? ImageUrls { get; set; }
        public List<Guid> FeatureIds { get; set; } = new List<Guid>();
    }

    public class UpdateVenueRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public string Type { get; set; } = "Lecture Room";
        public bool IsUnderMaintenance { get; set; }
        public List<string>? ImageUrls { get; set; }
        public List<Guid> FeatureIds { get; set; } = new List<Guid>();
    }

    public class VenueFilterRequest
    {
        public DateTime? Date { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public int? MinCapacity { get; set; }
        public string? Type { get; set; }
        public List<Guid>? RequiredFeatureIds { get; set; }
        public string? SearchQuery { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
