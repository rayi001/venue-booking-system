using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Api.DTOs;
using VenueBookingSystem.Application.Interfaces;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/password-reset")]
    public class PasswordResetController : ControllerBase
    {
        private readonly IPasswordResetService _passwordResetService;
        private readonly VenueBookingSystem.Application.Interfaces.Repositories.IUserRepository _userRepository;
        private readonly VenueBookingSystem.Application.Interfaces.Repositories.IPasswordResetTokenRepository _tokenRepository;

        public PasswordResetController(
            IPasswordResetService passwordResetService,
            VenueBookingSystem.Application.Interfaces.Repositories.IUserRepository userRepository,
            VenueBookingSystem.Application.Interfaces.Repositories.IPasswordResetTokenRepository tokenRepository)
        {
            _passwordResetService = passwordResetService;
            _userRepository = userRepository;
            _tokenRepository = tokenRepository;
        }

        [HttpPost("request")]
        public async Task<IActionResult> RequestReset(
            [FromBody] ForgotPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest("Email is required.");
            }

            await _passwordResetService.RequestPasswordResetAsync(request.Email);

            string? activeTokenStr = null;
            var user = await _userRepository.GetByEmailAsync(request.Email.Trim().ToLower());
            if (user != null)
            {
                var activeToken = await _tokenRepository.GetActiveTokenAsync(user.Id);
                activeTokenStr = activeToken?.Token;
            }

            return Ok(new
            {
                message = "Password reset token generated and sent to your email.",
                token = activeTokenStr
            });
        }




        [HttpGet("validate")]
        public async Task<IActionResult> Validate(
            [FromQuery] string token)
        {
            var valid =
                await _passwordResetService
                    .ValidateResetTokenAsync(token);


            if (!valid)
            {
                return BadRequest(
                    "Invalid or expired token.");
            }


            return Ok(new
            {
                message =
                "Token is valid."
            });
        }





        [HttpPost("reset")]
        public async Task<IActionResult> Reset(
            [FromBody] ResetPasswordRequest request)
        {
            try
            {
                await _passwordResetService
                    .ResetPasswordAsync(
                        request.Token,
                        request.NewPassword);


                return Ok(new
                {
                    message =
                    "Password has been reset successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}