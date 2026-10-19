using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Security;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FeatureController : ControllerBase
    {
        private readonly IVenueService _venueService;

        public FeatureController(IVenueService venueService)
        {
            _venueService = venueService;
        }

        [HttpGet]
        public async Task<IActionResult> GetFeatures()
        {
            var features = await _venueService.GetAllFeaturesAsync();
            return Ok(features);
        }

        [Authorize(Policy = AppPermissions.Features.Manage)]
        [HttpPost]
        public async Task<IActionResult> CreateFeature([FromBody] CreateFeatureDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { message = "Feature name is required." });

            var feature = await _venueService.CreateFeatureAsync(request.Name, request.Description ?? string.Empty);
            return Ok(feature);
        }
    }

    public class CreateFeatureDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}
