using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Api.DTOs;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        [Consumes("application/json")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Email and Password are required.");

            try
            {
                var user = await _authService.RegisterAsync(request.Email, request.Password, request.FirstName, request.LastName);
                return Ok(new { user.Id, user.Email, user.FirstName, user.LastName, user.Role });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("login")]
        [Consumes("application/json")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Email and Password are required.");

            try
            {
                var user = await _authService.LoginAsync(request.Email, request.Password);
                return Ok(new { user.Id, user.Email, user.FirstName, user.LastName, user.Role });
            }
            catch (Exception ex)
            {
                return Unauthorized(ex.Message);
            }
        }
    }
}
