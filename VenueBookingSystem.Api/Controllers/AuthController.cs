using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Api.DTOs;
using VenueBookingSystem.Application.Interfaces;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)

        public AuthController(
            IAuthService authService)
        {
            _authService = authService;
        }


        [AllowAnonymous]
        [HttpPost("register")]
        [Consumes("application/json")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        public async Task<IActionResult> Register(
            [FromBody] RegisterRequest request)
        {
<<<<<<< HEAD
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Email and Password are required." });
=======
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(
                    "Email and Password are required.");
            }

>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431

            try
            {
                var user = await _authService.RegisterAsync(request.Email, request.Password, request.FirstName, request.LastName);
                return Ok(new { user.Id, user.Email, user.FirstName, user.LastName, user.Role });
                var user =
                    await _authService.RegisterAsync(
                        request.Email,
                        request.Password,
                        request.FirstName,
                        request.LastName);


                return Ok(MapUserResponse(user));
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }



        [AllowAnonymous]
        [HttpPost("login")]
        [Consumes("application/json")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        public async Task<IActionResult> Login(
            [FromBody] LoginRequest request)
        {
<<<<<<< HEAD
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Email and Password are required." });
=======
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(
                    "Email and Password are required.");
            }

>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431

            try
            {
                var user = await _authService.LoginAsync(request.Email, request.Password);
                return Ok(new { user.Id, user.Email, user.FirstName, user.LastName, user.Role });
                var result =
                    await _authService.LoginAsync(
                        request.Email,
                        request.Password);


                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }



        [AllowAnonymous]
        [HttpPost("refresh")]
        [Consumes("application/json")]
        public async Task<IActionResult> Refresh(
            [FromBody] RefreshTokenRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                return BadRequest(
                    "Refresh token is required.");
            }


            try
            {
                var ipAddress =
                    HttpContext.Connection.RemoteIpAddress?
                        .ToString();


                var result =
                    await _authService.RefreshTokenAsync(
                        request.RefreshToken,
                        ipAddress);


                return Ok(result);
            }
            catch (Exception ex)
            {
                return Unauthorized(ex.Message);
            }
        }



        [Authorize]
        [HttpPost("logout")]
        [Consumes("application/json")]
        public async Task<IActionResult> Logout(
            [FromBody] LogoutRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                return BadRequest(
                    "Refresh token is required.");
            }


            try
            {
                await _authService.LogoutAsync(
                    request.RefreshToken);


                return Ok(
                    new
                    {
                        message =
                            "Logged out successfully."
                    });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }



        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var userIdClaim =
                User.FindFirst(
                    ClaimTypes.NameIdentifier);


            if (userIdClaim == null)
            {
                return Unauthorized(
                    "User identity not found.");
            }


            if (!Guid.TryParse(
                    userIdClaim.Value,
                    out var userId))
            {
                return Unauthorized(
                    "Invalid user identity.");
            }


            try
            {
                var user =
                    await _authService
                        .GetCurrentUserAsync(
                            userId);


                return Ok(
                    MapUserResponse(user));
            }
            catch (Exception ex)
            {
                return NotFound(ex.Message);
            }
        }




        private static UserResponse MapUserResponse(
            Domain.Entities.User user)
        {
            return new UserResponse
            {
                Id = user.Id,

                Email = user.Email,

                FirstName = user.FirstName,

                LastName = user.LastName,

                Role = user.Role == null
                    ? null
                    : new RoleResponse
                    {
                        Id = user.Role.Id,

                        Name = user.Role.Name,

                        Description = user.Role.Description
                    }
            };
        }
    }
}
}