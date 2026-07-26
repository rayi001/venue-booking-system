using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface IVenueService
    {
        Task<List<VenueDto>> GetVenuesAsync(VenueFilterRequest? filter = null);
        Task<VenueDto?> GetVenueByIdAsync(Guid id);
        Task<VenueDto> CreateVenueAsync(CreateVenueRequest request);
        Task<VenueDto> UpdateVenueAsync(Guid id, UpdateVenueRequest request);
        Task<VenueDto> ToggleMaintenanceAsync(Guid id);
        Task<bool> DeleteVenueAsync(Guid id);
        Task<List<FeatureDto>> GetAllFeaturesAsync();
        Task<FeatureDto> CreateFeatureAsync(string name, string description);
    }
}
