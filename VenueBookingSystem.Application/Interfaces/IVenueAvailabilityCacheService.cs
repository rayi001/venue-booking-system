using System;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface IVenueAvailabilityCacheService
    {
        Task<DailyAvailabilityResult> GetDailyAvailabilityAsync(
    VenueFilterRequest? filter = null);
        void InvalidateCache(Guid? venueId = null, DateTime? date = null);
    }
}
