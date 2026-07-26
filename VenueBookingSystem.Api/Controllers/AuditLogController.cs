using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Application.Interfaces;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuditLogController : ControllerBase
    {
        private readonly IAuditLogService _auditLogService;

        public AuditLogController(IAuditLogService auditLogService)
        {
            _auditLogService = auditLogService;
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpGet]
        public async Task<IActionResult> GetLogs([FromQuery] int limit = 100)
        {
            var logs = await _auditLogService.GetLogsAsync(limit);
            return Ok(logs);
        }
    }
}
