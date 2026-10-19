using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VenueBookingSystem.Application.Security;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/profile")]
    [Authorize]
    public class ProfileController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetProfile()
        {
            return Ok(new
            {
                UserId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier),

                Email = User.FindFirstValue(
                    ClaimTypes.Email),

                Role = User.FindFirstValue(
                    ClaimTypes.Role),

                Permissions = User.FindAll(AppPermissions.ClaimType).Select(c => c.Value).ToArray()
            });
        }
    }
}
