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
        public async Task<IActionResult> ExportTimetable([FromQuery] string format = "ics", [FromQuery] string? venueId = null)
        {
            Guid? parsedVenueId = null;
            if (!string.IsNullOrWhiteSpace(venueId) && Guid.TryParse(venueId.Trim(), out var parsedGuid))
            {
                parsedVenueId = parsedGuid;
            }

            var export = await _timetableService.ExportTimetableAsync(format, parsedVenueId);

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

        [Authorize]
        [HttpPost("request-import-document")]
        public async Task<IActionResult> RequestImportLecturerTimetableDocument(IFormFile file)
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
                var result = await _timetableService.SubmitTimetableImportRequestDocumentAsync(stream, file.FileName, userId);

                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Timetable Import Requested", ip, $"Submitted timetable document import request for '{file.FileName}' (Pending Admin Approval)");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpPost("request-import-original")]
        public async Task<IActionResult> RequestImportOriginalSemesterTimetable()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            try
            {
                var result = await _timetableService.SubmitTimetableImportRequestOriginalAsync(userId);

                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Semester Timetable Import Requested", ip, "Submitted Semester 3 2026 timetable import request (Pending Admin Approval)");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpGet("my-requests")]
        public async Task<IActionResult> GetMyImportRequests()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            var requests = await _timetableService.GetLecturerImportRequestsAsync(userId);
            return Ok(requests);
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpGet("admin/requests")]
        public async Task<IActionResult> GetAllImportRequests()
        {
            var requests = await _timetableService.GetAllImportRequestsAsync();
            return Ok(requests);
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpPost("admin/requests/{id}/approve")]
        public async Task<IActionResult> ApproveImportRequest(Guid id)
        {
            var adminIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (adminIdClaim == null || !Guid.TryParse(adminIdClaim.Value, out var adminId))
            {
                return Unauthorized(new { message = "Invalid admin user claims." });
            }

            try
            {
                var result = await _timetableService.ApproveImportRequestAsync(id, adminId);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(adminId, "Timetable Import Approved", ip, $"Admin approved and executed timetable import request ID '{id}' ({result.ImportedRows} entries, {result.GeneratedBookings} bookings)");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        public class RejectRequestDto
        {
            public string? Notes { get; set; }
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpPost("admin/requests/{id}/reject")]
        public async Task<IActionResult> RejectImportRequest(Guid id, [FromBody] RejectRequestDto? dto)
        {
            var adminIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (adminIdClaim == null || !Guid.TryParse(adminIdClaim.Value, out var adminId))
            {
                return Unauthorized(new { message = "Invalid admin user claims." });
            }

            try
            {
                var success = await _timetableService.RejectImportRequestAsync(id, adminId, dto?.Notes);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(adminId, "Timetable Import Rejected", ip, $"Admin rejected timetable import request ID '{id}'");

                return Ok(new { success = true, message = "Import request rejected." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        public class AdminImportOriginalDto
        {
            public Guid? LecturerId { get; set; }
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpPost("admin/import-document")]
        public async Task<IActionResult> AdminImportLecturerTimetableDocument(IFormFile file, [FromForm] Guid? lecturerId)
        {
            var adminIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            var adminId = (adminIdClaim != null && Guid.TryParse(adminIdClaim.Value, out var parsedAdminId)) ? parsedAdminId : Guid.Empty;
            var targetUserId = (lecturerId.HasValue && lecturerId.Value != Guid.Empty) ? lecturerId.Value : adminId;

            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "Please select a valid timetable document file (.pdf, .docx, .doc, .csv, .txt)." });
            }

            try
            {
                using var stream = file.OpenReadStream();
                var result = await _timetableService.ImportLecturerTimetableDocumentAsync(stream, file.FileName, targetUserId);

                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(adminId, "Admin Timetable Uploaded", ip, $"Admin imported {result.ImportedRows} timetable entries and created {result.GeneratedBookings} room reservations from '{file.FileName}'");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpPost("admin/import-original")]
        public async Task<IActionResult> AdminImportOriginalSemesterTimetable([FromBody] AdminImportOriginalDto? dto)
        {
            var adminIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            var adminId = (adminIdClaim != null && Guid.TryParse(adminIdClaim.Value, out var parsedAdminId)) ? parsedAdminId : Guid.Empty;
            var targetUserId = (dto?.LecturerId.HasValue == true && dto.LecturerId.Value != Guid.Empty) ? dto.LecturerId.Value : adminId;

            try
            {
                var result = await _timetableService.ImportOriginalSemesterTimetableAsync(targetUserId);

                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(adminId, "Admin Original Timetable Imported", ip, $"Admin imported {result.ImportedRows} timetable entries and generated {result.GeneratedBookings} weekly room reservations for Semester 3 2026");

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
