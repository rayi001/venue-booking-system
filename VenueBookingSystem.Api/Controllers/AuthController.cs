using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;
using VenueBookingSystem.Api.DTOs;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Security;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly Microsoft.Extensions.Configuration.IConfiguration _configuration;
        private readonly VenueBookingSystem.Application.Interfaces.Repositories.IEmailVerificationTokenRepository _tokenRepository;
        private readonly VenueBookingSystem.Application.Interfaces.Repositories.IUserRepository _userRepository;
        private readonly VenueBookingSystem.Application.Common.Settings.EmailSettings _emailSettings;

        public AuthController(
            IAuthService authService,
            Microsoft.Extensions.Configuration.IConfiguration configuration,
            VenueBookingSystem.Application.Interfaces.Repositories.IEmailVerificationTokenRepository tokenRepository,
            VenueBookingSystem.Application.Interfaces.Repositories.IUserRepository userRepository,
            Microsoft.Extensions.Options.IOptions<VenueBookingSystem.Application.Common.Settings.EmailSettings> emailSettings)
        {
            _authService = authService;
            _configuration = configuration;
            _tokenRepository = tokenRepository;
            _userRepository = userRepository;
            _emailSettings = emailSettings.Value;
        }

        [AllowAnonymous]
        [HttpGet("sso-config")]
        public IActionResult GetSsoConfig()
        {
            var ssoEnabled = _configuration.GetValue<bool>("SsoSettings:Enabled", true);
            var msEnabled = _configuration.GetValue<bool>("SsoSettings:Microsoft:Enabled", true);
            var msClientId = _configuration.GetValue<string>("SsoSettings:Microsoft:ClientId") ?? "00000000-0000-0000-0000-000000000000";
            var googleEnabled = _configuration.GetValue<bool>("SsoSettings:Google:Enabled", true);
            var googleClientId = _configuration.GetValue<string>("SsoSettings:Google:ClientId") ?? "enterprise-google-client-id";

            return Ok(new
            {
                enabled = ssoEnabled,
                providers = new[]
                {
                    new { id = "Microsoft", name = "Microsoft Entra ID", enabled = msEnabled, clientId = msClientId, icon = "🌐" },
                    new { id = "Google", name = "Google Workspace", enabled = googleEnabled, clientId = googleClientId, icon = "🔍" }
                }
            });
        }

        [AllowAnonymous]
        [HttpPost("sso-login")]
        [Consumes("application/json")]
        public async Task<IActionResult> SsoLogin([FromBody] SsoLoginRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email))
                return BadRequest(new { message = "Email is required for enterprise SSO login." });

            try
            {
                var result = await _authService.SsoLoginAsync(
                    request.Provider ?? "Microsoft",
                    request.Email,
                    request.FirstName,
                    request.LastName,
                    request.IdToken);

                return Ok(new
                {
                    accessToken = result.AccessToken,
                    refreshToken = result.RefreshToken,
                    user = new
                    {
                        id = result.UserId,
                        email = result.Email,
                        firstName = result.FirstName,
                        lastName = result.LastName,
                        roleName = result.Role,
                        permissions = result.Permissions
                    }
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }


        [AllowAnonymous]
        [HttpPost("register")]
        [Consumes("application/json")]
        public async Task<IActionResult> Register(
            [FromBody] RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Email and Password are required." });

            try
            {
                var user =
                    await _authService.RegisterAsync(
                        request.Email,
                        request.Password,
                        request.FirstName,
                        request.LastName,
                        request.Role);

                var activeToken = await _tokenRepository.GetActiveTokenAsync(user.Id);
                var verificationUrl = activeToken != null
                    ? $"{_emailSettings.VerificationBaseUrl}?token={Uri.EscapeDataString(activeToken.Token)}"
                    : null;

                var isVerified = user.IsEmailVerified;
                var msg = isVerified
                    ? "Registration successful! Your account is active and verified. You can now sign in."
                    : "Registration successful. Please check your email or click the instant verification button to verify your account.";

                return Ok(new
                {
                    message = msg,
                    isEmailVerified = isVerified,
                    verificationUrl = verificationUrl,
                    emailPreviewUrl = "/sent-emails/latest-verification.html",
                    user = new
                    {
                        id = user.Id,
                        email = user.Email,
                        firstName = user.FirstName,
                        lastName = user.LastName,
                        roleName = user.Role?.Name ?? "Lecturer",
                        permissions = user.Role == null
                            ? Array.Empty<string>()
                            : RolePermissionMap.GetPermissionsForRole(user.Role.Name),
                        isEmailVerified = user.IsEmailVerified
                    }
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }



        [AllowAnonymous]
        [HttpGet("quick-verify")]
        [HttpPost("quick-verify")]
        public async Task<IActionResult> QuickVerify([FromQuery] string? emailQuery, [FromBody] QuickVerifyRequest? bodyRequest)
        {
            var email = (!string.IsNullOrWhiteSpace(emailQuery) ? emailQuery : bodyRequest?.Email)?.Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(email))
            {
                return BadRequest(new { message = "Email is required." });
            }

            var user = await _userRepository.GetByEmailAsync(email);
            if (user == null)
            {
                return NotFound(new { message = $"No account found with email '{email}'." });
            }

            user.IsEmailVerified = true;
            user.VerifiedAt = DateTime.UtcNow;
            await _userRepository.UpdateAsync(user);

            var activeToken = await _tokenRepository.GetActiveTokenAsync(user.Id);
            if (activeToken != null)
            {
                activeToken.UsedAt = DateTime.UtcNow;
                await _tokenRepository.UpdateAsync(activeToken);
            }

            return Ok(new
            {
                message = $"Email {user.Email} has been successfully verified! You can now sign in.",
                isEmailVerified = true,
                user = new
                {
                    id = user.Id,
                    email = user.Email,
                    firstName = user.FirstName,
                    lastName = user.LastName,
                    roleName = user.Role?.Name ?? "Lecturer",
                    isEmailVerified = true
                }
            });
        }

        [AllowAnonymous]
        [HttpPost("login")]
        [Consumes("application/json")]
        public async Task<IActionResult> Login(
            [FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Email and Password are required." });

            try
            {
                var result =
                    await _authService.LoginAsync(
                        request.Email,
                        request.Password);

                return Ok(new
                {
                    accessToken = result.AccessToken,
                    refreshToken = result.RefreshToken,
                    user = new
                    {
                        id = result.UserId,
                        email = result.Email,
                        firstName = result.FirstName,
                        lastName = result.LastName,
                        roleName = result.Role,
                        permissions = result.Permissions
                    }
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("verify your email"))
                {
                    string? vUrl = null;
                    try
                    {
                        var u = await _userRepository.GetByEmailAsync(request.Email.Trim().ToLower());
                        if (u != null)
                        {
                            var tok = await _tokenRepository.GetActiveTokenAsync(u.Id);
                            if (tok != null) vUrl = $"{_emailSettings.VerificationBaseUrl}?token={Uri.EscapeDataString(tok.Token)}";
                        }
                    }
                    catch { }
                    return BadRequest(new
                    {
                        message = ex.Message,
                        isEmailVerified = false,
                        verificationUrl = vUrl,
                        email = request.Email.Trim().ToLower(),
                        emailPreviewUrl = "/sent-emails/latest-verification.html"
                    });
                }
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

        [Authorize]
        [HttpPost("change-password")]
        [Consumes("application/json")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new { message = "Current password and new password are required." });

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
                return Unauthorized(new { message = "User identity not found." });

            try
            {
                await _authService.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword);
                return Ok(new { message = "Password changed successfully." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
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
