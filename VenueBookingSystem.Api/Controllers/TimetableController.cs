using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Application.Interfaces;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TimetableController : ControllerBase
    {
        private readonly ITimetableService _timetableService;
        private readonly IAuditLogService _auditLogService;

        public TimetableController(ITimetableService timetableService, IAuditLogService auditLogService)
        {
            _timetableService = timetableService;
            _auditLogService = auditLogService;
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpPost("upload")]
        public async Task<IActionResult> UploadTimetable(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "Please select a valid CSV timetable file." });
            }

            try
            {
                using var stream = file.OpenReadStream();
                var result = await _timetableService.UploadTimetableCsvAsync(stream);

                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(null, "Timetable Uploaded", ip, $"Imported {result.ImportedRows} of {result.TotalRows} timetable rows from '{file.FileName}'");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("venue/{venueId}")]
        public async Task<IActionResult> GetTimetableForVenue(Guid venueId)
        {
            var entries = await _timetableService.GetTimetableForVenueAsync(venueId);
            return Ok(entries);
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAllTimetableEntries()
        {
            var entries = await _timetableService.GetAllTimetableEntriesAsync();
            return Ok(entries);
        }

        [AllowAnonymous]
        [HttpGet("export")]
        public async Task<IActionResult> ExportTimetable([FromQuery] string format = "ics", [FromQuery] Guid? venueId = null)
        {
            var export = await _timetableService.ExportTimetableAsync(format, venueId);

            return File(
                export.Content,
                export.ContentType,
                export.FileName);
        }
    }
}
