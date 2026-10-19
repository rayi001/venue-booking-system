using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VenueBookingSystem.Api.DTOs;
using VenueBookingSystem.Application.Common.Settings;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Interfaces.Repositories;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EmailVerificationController : ControllerBase
    {
        private readonly IEmailVerificationService _emailVerificationService;
        private readonly IEmailVerificationTokenRepository _tokenRepository;
        private readonly IUserRepository _userRepository;
        private readonly EmailSettings _emailSettings;

        public EmailVerificationController(
            IEmailVerificationService emailVerificationService,
            IEmailVerificationTokenRepository tokenRepository,
            IUserRepository userRepository,
            IOptions<EmailSettings> settings)
        {
            _emailVerificationService = emailVerificationService;
            _tokenRepository = tokenRepository;
            _userRepository = userRepository;
            _emailSettings = settings.Value;
        }


        [HttpGet("verify")]
        public async Task<IActionResult> Verify(
            [FromQuery] string token)
        {
            var successUrl = _emailSettings.EmailVerifiedRedirectUrl;
            var failedUrl =  _emailSettings.EmailVerificationFailedRedirectUrl;

            if (string.IsNullOrWhiteSpace(token))
            {
                return Redirect(AppendQueryString(failedUrl, "verification", "failed"));
            }

            string? userEmail = null;
            try
            {
                var tokenEntity = await _tokenRepository.GetByTokenAsync(token);
                userEmail = tokenEntity?.User?.Email;
            }
            catch { }

            var result =
                await _emailVerificationService
                    .VerifyEmailAsync(token);

            if (result)
            {
                var redirectUrl = successUrl;
                if (!string.IsNullOrWhiteSpace(userEmail))
                {
                    redirectUrl = AppendQueryString(redirectUrl, "email", userEmail);
                }
                return Redirect(AppendQueryString(redirectUrl, "verification", "success"));
            }

            return Redirect(AppendQueryString(failedUrl, "verification", "failed"));
        }

        [HttpPost("resend")]
        public async Task<IActionResult> Resend(
    [FromBody] ResendVerificationRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest("Email is required.");
            }


            var user = await _userRepository
                .GetByEmailAsync(request.Email);


            if (user == null)
            {
                return BadRequest(
                    "No account exists with this email address.");
            }


            if (user.IsEmailVerified)
            {
                return BadRequest(
                    "This email address has already been verified.");
            }


            if (!user.IsActive)
            {
                return BadRequest(
                    "This account has been disabled.");
            }


            await _emailVerificationService
                .ResendVerificationEmailAsync(user);


            return Ok(new
            {
                message = "Verification email has been resent."
            });
        }
        private static string AppendQueryString(
            string url,
            string key,
            string value)
        {
            var separator = url.Contains('?') ? '&' : '?';
            return $"{url}{separator}{Uri.EscapeDataString(key)}={Uri.EscapeDataString(value)}";
        }

    }
}