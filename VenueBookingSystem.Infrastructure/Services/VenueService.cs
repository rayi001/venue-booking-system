using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Infrastructure.Services
{
    public class VenueService : IVenueService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVenueAvailabilityCacheService _cacheService;

        public VenueService(ApplicationDbContext context, IVenueAvailabilityCacheService cacheService)
        {
            _context = context;
            _cacheService = cacheService;
        }

        public async Task<List<VenueDto>> GetVenuesAsync(VenueFilterRequest? filter = null)
        {
            var query = _context.Venues
                .AsNoTracking()
                .Include(v => v.VenueFeatures)
                .ThenInclude(vf => vf.Feature)
                .AsQueryable();

            if (filter != null)
            {
                if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
                {
                    var search = filter.SearchQuery.Trim().ToLower();
                    query = query.Where(v => v.Name.ToLower().Contains(search) || v.Code.ToLower().Contains(search) || v.Location.ToLower().Contains(search));
                }

                if (filter.MinCapacity.HasValue)
                {
                    query = query.Where(v => v.Capacity >= filter.MinCapacity.Value);
                }

                if (!string.IsNullOrWhiteSpace(filter.Type) && filter.Type != "All")
                {
                    query = query.Where(v => v.Type == filter.Type);
                }

                if (filter.RequiredFeatureIds != null && filter.RequiredFeatureIds.Count > 0)
                {
                    foreach (var featureId in filter.RequiredFeatureIds)
                    {
                        query = query.Where(v => v.VenueFeatures.Any(vf => vf.FeatureId == featureId));
                    }
                }
            }

            var venues = await query.OrderBy(v => v.Name).ToListAsync();

            return venues.Select(MapToVenueDto).ToList();
        }

        public async Task<VenueDto?> GetVenueByIdAsync(Guid id)
        {
            var venue = await _context.Venues
                .AsNoTracking()
                .Include(v => v.VenueFeatures)
                .ThenInclude(vf => vf.Feature)
                .FirstOrDefaultAsync(v => v.Id == id);

            return venue == null ? null : MapToVenueDto(venue);
        }

        public async Task<VenueDto> CreateVenueAsync(CreateVenueRequest request)
        {
            var nameTrimmed = request.Name.Trim();
            var codeTrimmed = request.Code.Trim();

            // Validate Unique Room Name
            var nameExists = await _context.Venues.AnyAsync(v => v.Name.ToLower() == nameTrimmed.ToLower());
            if (nameExists)
            {
                throw new InvalidOperationException($"A room with the name '{nameTrimmed}' already exists. Room name must be unique.");
            }

            // Validate Unique Room Code
            if (!string.IsNullOrWhiteSpace(codeTrimmed))
            {
                var codeExists = await _context.Venues.AnyAsync(v => v.Code.ToLower() == codeTrimmed.ToLower());
                if (codeExists)
                {
                    throw new InvalidOperationException($"A room with the code '{codeTrimmed}' already exists. Room code must be unique.");
                }
            }

            var images = request.ImageUrls != null ? request.ImageUrls.Where(u => !string.IsNullOrWhiteSpace(u)).Take(6).ToList() : new List<string>();

            var venue = new Venue
            {
                Id = Guid.NewGuid(),
                Name = nameTrimmed,
                Code = codeTrimmed,
                Location = request.Location.Trim(),
                Capacity = request.Capacity,
                Type = request.Type,
                IsUnderMaintenance = false,
                ImageUrls = System.Text.Json.JsonSerializer.Serialize(images),
                CreatedAt = DateTime.UtcNow
            };

            await _context.Venues.AddAsync(venue);

            if (request.FeatureIds != null && request.FeatureIds.Count > 0)
            {
                foreach (var featureId in request.FeatureIds.Distinct())
                {
                    await _context.VenueFeatures.AddAsync(new VenueFeature
                    {
                        VenueId = venue.Id,
                        FeatureId = featureId
                    });
                }
            }

            await _context.SaveChangesAsync();
            return (await GetVenueByIdAsync(venue.Id))!;
        }

        public async Task<VenueDto> UpdateVenueAsync(Guid id, UpdateVenueRequest request)
        {
            var venue = await _context.Venues
                .Include(v => v.VenueFeatures)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (venue == null)
            {
                throw new Exception("Room not found.");
            }

            var nameTrimmed = request.Name.Trim();
            var codeTrimmed = request.Code.Trim();

            // Validate Unique Room Name for other venues
            var nameExists = await _context.Venues.AnyAsync(v => v.Id != id && v.Name.ToLower() == nameTrimmed.ToLower());
            if (nameExists)
            {
                throw new InvalidOperationException($"Another room with the name '{nameTrimmed}' already exists. Room name must be unique.");
            }

            // Validate Unique Room Code for other venues
            if (!string.IsNullOrWhiteSpace(codeTrimmed))
            {
                var codeExists = await _context.Venues.AnyAsync(v => v.Id != id && v.Code.ToLower() == codeTrimmed.ToLower());
                if (codeExists)
                {
                    throw new InvalidOperationException($"Another room with the code '{codeTrimmed}' already exists. Room code must be unique.");
                }
            }

            var images = request.ImageUrls != null ? request.ImageUrls.Where(u => !string.IsNullOrWhiteSpace(u)).Take(6).ToList() : new List<string>();

            venue.Name = nameTrimmed;
            venue.Code = codeTrimmed;
            venue.Location = request.Location.Trim();
            venue.Capacity = request.Capacity;
            venue.Type = request.Type;
            venue.IsUnderMaintenance = request.IsUnderMaintenance;
            venue.ImageUrls = System.Text.Json.JsonSerializer.Serialize(images);
            venue.UpdatedAt = DateTime.UtcNow;

            _context.VenueFeatures.RemoveRange(venue.VenueFeatures);

            if (request.FeatureIds != null && request.FeatureIds.Count > 0)
            {
                foreach (var featureId in request.FeatureIds.Distinct())
                {
                    await _context.VenueFeatures.AddAsync(new VenueFeature
                    {
                        VenueId = venue.Id,
                        FeatureId = featureId
                    });
                }
            }

            await _context.SaveChangesAsync();
            return (await GetVenueByIdAsync(id))!;
        }

        public async Task<VenueDto> ToggleMaintenanceAsync(Guid id)
        {
            var venue = await _context.Venues.FindAsync(id);
            if (venue == null)
            {
                throw new Exception("Room not found.");
            }

            venue.IsUnderMaintenance = !venue.IsUnderMaintenance;
            venue.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            _cacheService.InvalidateCache(venue.Id);
            return (await GetVenueByIdAsync(id))!;
        }

        public async Task<bool> DeleteVenueAsync(Guid id)
        {
            var venue = await _context.Venues.FindAsync(id);
            if (venue == null) return false;

            _context.Venues.Remove(venue);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<FeatureDto>> GetAllFeaturesAsync()
        {
            var features = await _context.Features.OrderBy(f => f.Name).ToListAsync();
            return features.Select(f => new FeatureDto
            {
                Id = f.Id,
                Name = f.Name,
                Description = f.Description
            }).ToList();
        }

        public async Task<FeatureDto> CreateFeatureAsync(string name, string description)
        {
            var feature = new Feature
            {
                Id = Guid.NewGuid(),
                Name = name.Trim(),
                Description = description.Trim()
            };

            await _context.Features.AddAsync(feature);
            await _context.SaveChangesAsync();

            return new FeatureDto
            {
                Id = feature.Id,
                Name = feature.Name,
                Description = feature.Description
            };
        }

        private static VenueDto MapToVenueDto(Venue v)
        {
            List<string> imageList;
            try
            {
                imageList = !string.IsNullOrWhiteSpace(v.ImageUrls)
                    ? System.Text.Json.JsonSerializer.Deserialize<List<string>>(v.ImageUrls) ?? new List<string>()
                    : new List<string>();
            }
            catch
            {
                imageList = new List<string>();
            }

            return new VenueDto
            {
                Id = v.Id,
                Name = v.Name,
                Code = v.Code,
                Location = v.Location,
                Capacity = v.Capacity,
                Type = v.Type,
                IsUnderMaintenance = v.IsUnderMaintenance,
                ImageUrls = imageList,
                Features = v.VenueFeatures.Select(vf => new FeatureDto
                {
                    Id = vf.Feature.Id,
                    Name = vf.Feature.Name,
                    Description = vf.Feature.Description
                }).ToList()
            };
        }
    }
}
