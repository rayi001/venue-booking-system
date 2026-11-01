using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading.Tasks;
using VenueBookingSystem.Api.DTOs;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Security;

namespace VenueBookingSystem.Api.Controllers
{
    [Route("api/user")]
    public class UserController : BaseApiController
    {
        private readonly IUserService _userService;


        public UserController(
            IUserService userService)
        {
            _userService = userService;
        }



        [HttpGet("me")]
        public IActionResult Me()
        {
            return Ok(new
            {
                Id = CurrentUserId,

                Email = CurrentUserEmail,

                Name = CurrentUserName,

                Role = CurrentUserRole,

                Permissions = CurrentUserPermissions
            });
        }





        [Authorize(Policy = AppPermissions.Users.View)]
        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                var users =
                    await _userService
                        .GetAllUsersAsync();

                var dtos = users.Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.FirstName,
                    u.LastName,
                    u.RoleId,
                    RoleName = u.Role?.Name ?? (u.RoleId == 1 ? "Administrator" : "Lecturer"),
                    u.IsActive,
                    u.IsEmailVerified
                });

                return Ok(dtos);
            }
            catch (Exception ex)
            {
                return BadRequest(
                    ex.Message);
            }
        }





        [Authorize(Policy = AppPermissions.Users.View)]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(
            Guid id)
        {
            try
            {
                var user =
                    await _userService
                        .GetUserByIdAsync(id);


                return Ok(user);
            }
            catch (Exception ex)
            {
                return NotFound(
                    ex.Message);
            }
        }





        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(
            Guid id,
            [FromBody] UpdateUserRequest request)
        {
            if (id != CurrentUserId &&
                !HasPermission(AppPermissions.Users.View))
            {
                return Forbid();
            }


            try
            {
                var user =
                    await _userService
                        .UpdateUserAsync(
                            id,
                            request.FirstName,
                            request.LastName,
                            request.Email);


                return Ok(user);
            }
            catch (Exception ex)
            {
                return BadRequest(
                    ex.Message);
            }
        }





        [Authorize(Policy = AppPermissions.Users.ManageRoles)]
        [HttpPut("{id}/role")]
        public async Task<IActionResult> UpdateRole(
            Guid id,
            [FromBody] UpdateUserRoleRequest request)
        {
            try
            {
                var user =
                    await _userService
                        .UpdateUserRoleAsync(
                            id,
                            request.RoleId);


                return Ok(new
                {
                    user.Id,
                    user.Email,
                    user.FirstName,
                    user.LastName,
                    user.RoleId,
                    RoleName = user.Role?.Name ?? (user.RoleId == 1 ? "Administrator" : "Lecturer"),
                    user.IsActive,
                    user.ProfileImageUrl
                });
            }
            catch (Exception ex)
            {
                return BadRequest(
                    ex.Message);
            }
        }





        [Authorize(Policy = AppPermissions.Users.ManageStatus)]
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(
            Guid id,
            [FromBody] UpdateUserStatusRequest request)
        {
            try
            {
                var user =
                    await _userService
                        .UpdateUserStatusAsync(
                            id,
                            request.IsActive);


                return Ok(new
                {
                    user.Id,
                    user.Email,
                    user.FirstName,
                    user.LastName,
                    user.RoleId,
                    RoleName = user.Role?.Name ?? (user.RoleId == 1 ? "Administrator" : "Lecturer"),
                    user.IsActive,
                    user.ProfileImageUrl
                });
            }
            catch (Exception ex)
            {
                return BadRequest(
                    ex.Message);
            }
        }





        [Authorize(Policy = AppPermissions.Users.Delete)]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(
            Guid id)
        {
            try
            {
                await _userService
                        .DeleteUserAsync(id);


                return Ok(new
                {
                    message =
                        "User account deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }

        [Authorize(Policy = AppPermissions.Users.ManageStatus)]
        [HttpPost("/api/admin/users/{id}/verify-email")]
        //[HttpPost("/api/users/{id}/verify-email")]
        //[HttpPost("{id}/verify-email")]
        public async Task<IActionResult> AdminVerifyEmail(Guid id)
        {
            try
            {
                var adminUserId = CurrentUserId != Guid.Empty ? CurrentUserId : (Guid?)null;
                var user = await _userService.VerifyUserEmailAsync(id, adminUserId);

                return Ok(new
                {
                    user.Id,
                    user.Email,
                    user.FirstName,
                    user.LastName,
                    user.RoleId,
                    RoleName = user.Role?.Name ?? (user.RoleId == 1 ? "Administrator" : "Lecturer"),
                    user.IsActive,
                    user.IsEmailVerified,
                    permissions = CurrentUserPermissions,
                    message = "User email verified successfully by Administrator."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userId = CurrentUserId;
            if (userId == Guid.Empty) return Unauthorized(new { message = "Invalid user identity." });

            try
            {
                var user = await _userService.GetUserByIdAsync(userId);
                return Ok(new
                {
                    user.Id,
                    user.Email,
                    user.FirstName,
                    user.LastName,
                    user.RoleId,
                    RoleName = user.Role?.Name ?? (user.RoleId == 1 ? "Administrator" : "Lecturer"),
                    permissions = CurrentUserPermissions,
                    user.ProfileImageUrl
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto request)
        {
            var userId = CurrentUserId;
            if (userId == Guid.Empty) return Unauthorized(new { message = "Invalid user identity." });

            try
            {
                var user = await _userService.UpdateProfileAsync(userId, request.FirstName, request.LastName, request.Email, request.ProfileImageUrl);
                return Ok(new
                {
                    user.Id,
                    user.Email,
                    user.FirstName,
                    user.LastName,
                    user.RoleId,
                    RoleName = user.Role?.Name ?? (user.RoleId == 1 ? "Administrator" : "Lecturer"),
                    permissions = CurrentUserPermissions,
                    user.ProfileImageUrl
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpPost("upload-avatar")]
        public async Task<IActionResult> UploadAvatar(Microsoft.AspNetCore.Http.IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "No image file provided." });
            }

            var folder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "wwwroot", "uploads", "avatars");
            if (!System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.CreateDirectory(folder);
            }

            var ext = System.IO.Path.GetExtension(file.FileName);
            var filename = $"{Guid.NewGuid()}{ext}";
            var path = System.IO.Path.Combine(folder, filename);

            using (var stream = new System.IO.FileStream(path, System.IO.FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var url = $"/uploads/avatars/{filename}";
            return Ok(new { profileImageUrl = url });
        }
    }

    public class UpdateProfileDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? ProfileImageUrl { get; set; }
    }
}
