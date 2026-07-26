using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using VenueBookingSystem.Api.DTOs;
using VenueBookingSystem.Application.Interfaces;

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

                Role = CurrentUserRole
            });
        }





        [Authorize(Roles = "Administrator")]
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
                    u.IsActive
                });

                return Ok(dtos);
            }
            catch (Exception ex)
            {
                return BadRequest(
                    ex.Message);
            }
        }





        [Authorize(Roles = "Administrator")]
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
                !User.IsInRole("Administrator"))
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





        [Authorize(Roles = "Administrator")]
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


                return Ok(user);
            }
            catch (Exception ex)
            {
                return BadRequest(
                    ex.Message);
            }
        }





        [Authorize(Roles = "Administrator")]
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


                return Ok(user);
            }
            catch (Exception ex)
            {
                return BadRequest(
                    ex.Message);
            }
        }





        [Authorize(Roles = "Administrator")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(
            Guid id)
        {
            try
            {
                await _userService
                        .DeactivateUserAsync(id);


                return Ok(new
                {
                    message =
                        "User deactivated successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(
                    ex.Message);
            }
        }
    }
}