using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Api.DTOs;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Security;

namespace VenueBookingSystem.Api.Controllers;

[ApiController]
[Route("api/role")]
[Authorize(Policy = AppPermissions.Roles.View)]
public class RoleController : BaseApiController
{
    private readonly IRoleRepository _roleRepository;

    public RoleController(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllRoles()
    {
        var roles = await _roleRepository.GetAllAsync();

        return Ok(roles.Select(role => new RoleResponse
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description
        }));
    }
}
