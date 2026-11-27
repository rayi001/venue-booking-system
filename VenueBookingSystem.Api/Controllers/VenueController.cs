using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Security;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VenueController : ControllerBase
    {
        private readonly IVenueService _venueService;
        private readonly IAuditLogService _auditLogService;
        private readonly IVenueAvailabilityCacheService _cacheService;

        public VenueController(
            IVenueService venueService,
            IAuditLogService auditLogService,
            IVenueAvailabilityCacheService cacheService)
        {
            _venueService = venueService;
            _auditLogService = auditLogService;
            _cacheService = cacheService;
        }

        [HttpGet]
        public async Task<IActionResult> GetVenues([FromQuery] VenueFilterRequest filter)
        {
            var venues = await _venueService.GetVenuesAsync(filter);
            return Ok(venues);
        }

        [HttpGet("daily-availability")]
        public async Task<IActionResult> GetDailyAvailability([FromQuery] DateTime? date, [FromQuery] VenueFilterRequest? filter = null, [FromQuery] bool forceRefresh = false)
        {
            filter ??= new VenueFilterRequest();

            if (!filter.Date.HasValue)
            {
                filter.Date = DateTime.UtcNow.Date;
            }

            if (forceRefresh)
            {
                _cacheService.InvalidateCache(date: filter.Date.Value.Date);
            }

            var result = await _cacheService.GetDailyAvailabilityAsync(filter);

            Response.Headers["X-Cache-Hit"] =
                result.IsCacheHit ? "true" : "false";
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetVenueById(Guid id)
        {
            var venue = await _venueService.GetVenueByIdAsync(id);
            if (venue == null) return NotFound(new { message = "Room not found." });
            return Ok(venue);
        }

        [Authorize(Policy = AppPermissions.Venues.Manage)]
        [HttpPost]
        public async Task<IActionResult> CreateVenue([FromBody] CreateVenueRequest request)
        {
            try
            {
                var venue = await _venueService.CreateVenueAsync(request);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(null, "Room Created", ip, $"Created room '{venue.Name}' ({venue.Code})");
                return Ok(venue);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = AppPermissions.Venues.Manage)]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateVenue(Guid id, [FromBody] UpdateVenueRequest request)
        {
            try
            {
                var venue = await _venueService.UpdateVenueAsync(id, request);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(null, "Room Updated", ip, $"Updated room '{venue.Name}'");
                return Ok(venue);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = AppPermissions.Venues.Manage)]
        [HttpPut("{id}/toggle-maintenance")]
        public async Task<IActionResult> ToggleMaintenance(Guid id)
        {
            try
            {
                var venue = await _venueService.ToggleMaintenanceAsync(id);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                var statusStr = venue.IsUnderMaintenance ? "Deactivated (Under Maintenance)" : "Activated";
                await _auditLogService.LogAsync(null, "Room Maintenance Toggled", ip, $"{statusStr} room '{venue.Name}' ({venue.Code})");
                return Ok(venue);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = AppPermissions.Venues.Manage)]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVenue(Guid id)
        {
            var success = await _venueService.DeleteVenueAsync(id);
            if (!success) return NotFound(new { message = "Room not found." });

            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            await _auditLogService.LogAsync(null, "Room Deleted", ip, $"Deleted room {id}");

            return Ok(new { message = "Room deleted successfully." });
        }

        [Authorize(Policy = AppPermissions.Venues.Manage)]
        [HttpPost("upload-image")]
        public async Task<IActionResult> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Please select a valid image file." });

            try
            {
                var webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var uploadsFolder = Path.Combine(webRoot, "uploads", "venues");

                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var imageUrl = $"/uploads/venues/{fileName}";
                return Ok(new { imageUrl });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
