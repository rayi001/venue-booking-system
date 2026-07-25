using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Authorize]
    public abstract class BaseApiController : ControllerBase
    {
        protected Guid CurrentUserId
        {
            get
            {
                var value =
                    User.FindFirstValue(
                        ClaimTypes.NameIdentifier);

                return Guid.Parse(value!);
            }
        }

        protected string CurrentUserEmail =>
            User.FindFirstValue(
                ClaimTypes.Email)
            ?? string.Empty;

        protected string CurrentUserName =>
            User.FindFirstValue(
                ClaimTypes.Name)
            ?? string.Empty;

        protected string CurrentUserRole =>
            User.FindFirstValue(
                ClaimTypes.Role)
            ?? string.Empty;
    }
}