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


        public PasswordResetController(
            IPasswordResetService passwordResetService)
        {
            _passwordResetService = passwordResetService;
        }



        [HttpPost("request")]
        public async Task<IActionResult> RequestReset(
            [FromBody] ForgotPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest(
                    "Email is required.");
            }


            await _passwordResetService
                .RequestPasswordResetAsync(request.Email);


            return Ok(new
            {
                message =
                "If an account exists, a password reset email has been sent."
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