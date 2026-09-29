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

        [Authorize]
        [HttpPost("import-document")]
        public async Task<IActionResult> ImportLecturerTimetableDocument(IFormFile file)
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "Please select a valid timetable document file (.pdf, .docx, .doc, .csv, .txt)." });
            }

            try
            {
                using var stream = file.OpenReadStream();
                var result = await _timetableService.ImportLecturerTimetableDocumentAsync(stream, file.FileName, userId);

                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Lecturer Timetable Uploaded", ip, $"Imported {result.ImportedRows} timetable entries and created {result.GeneratedBookings} room reservations from '{file.FileName}'");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpPost("import-original-semester")]
        public async Task<IActionResult> ImportOriginalSemesterTimetable()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            try
            {
                var result = await _timetableService.ImportOriginalSemesterTimetableAsync(userId);

                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Original Timetable Imported", ip, $"Imported {result.ImportedRows} timetable entries and generated {result.GeneratedBookings} weekly room reservations for Semester 3 2026");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
