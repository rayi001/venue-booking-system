using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Security;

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

        [Authorize(Policy = AppPermissions.AuditLogs.View)]
        [HttpGet]
        public async Task<IActionResult> GetLogs([FromQuery] int limit = 100, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
        {
            var effectiveLimit = pageSize > 0 ? pageSize : limit;
            var logs = await _auditLogService.GetLogsAsync(effectiveLimit);
            var totalCount = logs.Count;
            var totalPages = effectiveLimit > 0 ? (int)Math.Ceiling(totalCount / (double)effectiveLimit) : 0;

            Response.Headers.Append("X-Pagination", System.Text.Json.JsonSerializer.Serialize(new {
                pageNumber,
                pageSize = effectiveLimit,
                totalCount,
                totalPages
            }));

            return Ok(logs);
        }
    }
}
