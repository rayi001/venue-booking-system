using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Security;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BookingController : ControllerBase
    {
        private readonly IBookingService _bookingService;
        private readonly IAuditLogService _auditLogService;

        public BookingController(IBookingService bookingService, IAuditLogService auditLogService)
        {
            _bookingService = bookingService;
            _auditLogService = auditLogService;
        }

        [HttpPost("check-availability")]
        public async Task<IActionResult> CheckAvailability([FromBody] CheckAvailabilityRequest request)
        {
            var result = await _bookingService.CheckAvailabilityAsync(request);
            return Ok(result);
        }

        [Authorize]
        [HttpPost("upload-document")]
        public async Task<IActionResult> UploadBookingDocument(Microsoft.AspNetCore.Http.IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "No document file uploaded." });
            }

            var uploadsFolder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "wwwroot", "uploads", "documents");
            if (!System.IO.Directory.Exists(uploadsFolder))
            {
                System.IO.Directory.CreateDirectory(uploadsFolder);
            }

            var fileExt = System.IO.Path.GetExtension(file.FileName);
            var uniqueFileName = $"{Guid.NewGuid()}{fileExt}";
            var filePath = System.IO.Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new System.IO.FileStream(filePath, System.IO.FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var fileUrl = $"/uploads/documents/{uniqueFileName}";
            return Ok(new { documentUrl = fileUrl });
        }

        [Authorize(Policy = "BookingRequester")]
        [HttpPost]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            try
            {
                var booking = await _bookingService.CreateBookingAsync(userId, request);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Booking Created", ip, $"Booked room '{booking.VenueName}' for {booking.StartTime:g} - {booking.EndTime:g}");
                return Ok(booking);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpGet("my-bookings")]
        public async Task<IActionResult> GetMyBookings(
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            var allUserBookings = await _bookingService.GetUserBookingsAsync(userId);

            var validPageNumber = pageNumber > 0 ? pageNumber : 1;
            var validPageSize = pageSize > 0 ? Math.Min(pageSize, 100) : 10;

            var totalCount = allUserBookings.Count;
            var totalPages = (int)Math.Ceiling(
                totalCount / (double)validPageSize);

            var bookings = allUserBookings
                .Skip((validPageNumber - 1) * validPageSize)
                .Take(validPageSize)
                .ToList();

            Response.Headers["X-Pagination"] =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    pageNumber = validPageNumber,
                    pageSize = validPageSize,
                    totalCount,
                    totalPages
                });

            return Ok(bookings);
        }

        //[Authorize(Policy = AppPermissions.Bookings.Manage)]
        [Authorize(Policy = "AdministratorOnly")]
        [HttpGet("all")]
        public async Task<IActionResult> GetAllBookings([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 100)
        {
            var bookings = await _bookingService.GetAllBookingsAsync();
            var totalCount = bookings.Count;
            var pageSizeValue = pageSize > 0 ? pageSize : 10;
            var pageNumberValue = pageNumber > 0 ? pageNumber : 1;
            var pagedBookings = bookings
            .Skip((pageNumberValue - 1) * pageSizeValue)
            .Take(pageSizeValue)
            .ToList();

            var totalPages = (int)Math.Ceiling(
            totalCount / (double)pageSizeValue);
            Response.Headers["X-Pagination"] =
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    pageNumber = pageNumberValue,
                    pageSize = pageSizeValue,
                    totalCount,
                    totalPages
                });
            
            return Ok(pagedBookings);
        }

        [Authorize]
        [HttpPost("{id}/cancel")]
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelBooking(Guid id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            var isAdmin = User.IsInRole("Administrator");

            try
            {
                var success = await _bookingService.CancelBookingAsync(userId, id, isAdmin);
                if (!success) return NotFound(new { message = "Booking not found." });

                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Booking Cancelled", ip, $"Cancelled booking {id}");

                return Ok(new { message = "Booking cancelled successfully." });
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException != null ? $"{ex.Message} -> {ex.InnerException.Message}" : ex.Message;
                return BadRequest(new { message = msg });
            }
        }

        [Authorize]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetBookingById(Guid id)
        {
            var booking = await _bookingService.GetBookingByIdAsync(id);
            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            return Ok(booking);
        }

        [Authorize]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateBooking(Guid id, [FromBody] UpdateBookingRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            var isAdmin = User.IsInRole("Administrator");

            try
            {
                var booking = await _bookingService.UpdateBookingAsync(userId, id, request, isAdmin);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Booking Updated", ip, $"Updated booking {id} for {booking.VenueName}");
                return Ok(booking);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingBookings()
        {
            var bookings = await _bookingService.GetPendingBookingsAsync();
            return Ok(bookings);
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpPost("{id}/approve")]
        public async Task<IActionResult> ApproveBooking(Guid id, [FromBody] ApproveBookingRequest? request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            try
            {
                var booking = await _bookingService.ApproveBookingAsync(id, userId, request);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Booking Approved", ip, $"Approved booking {id} for {booking.VenueName}");
                return Ok(booking);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpPost("{id}/reject")]
        public async Task<IActionResult> RejectBooking(Guid id, [FromBody] RejectBookingRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            try
            {
                var booking = await _bookingService.RejectBookingAsync(id, userId, request);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Booking Rejected", ip, $"Rejected booking {id}: {request.Reason}");
                return Ok(booking);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = "BookingRequester")]
        [HttpPost("recurring")]
        public async Task<IActionResult> CreateRecurringBooking([FromBody] CreateRecurringBookingRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            try
            {
                var result = await _bookingService.CreateRecurringBookingAsync(userId, request);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Recurring Booking Created", ip,
                    $"Created {result.TotalBookingsCreated} recurring bookings (Group: {result.RecurringGroupId})");
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpGet("statistics")]
        public async Task<IActionResult> GetStatistics()
        {
            var stats = await _bookingService.GetStatisticsAsync();
            return Ok(stats);
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpGet("utilization-report")]
        public async Task<IActionResult> GetUtilizationReport()
        {
            var report = await _bookingService.GetUtilizationReportAsync();
            return Ok(report);
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpPost("{id}/reallocate")]
        public async Task<IActionResult> ReallocateBooking(Guid id, [FromBody] ReallocateBookingRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            try
            {
                var booking = await _bookingService.ReallocateBookingAsync(id, request.NewVenueId, request.Comment, userId);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Booking Reallocated", ip, $"Reallocated booking {id} to {booking.VenueName}. Comment: {request.Comment}");
                return Ok(booking);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = "AdministratorOnly")]
        [HttpPost("{id}/cancel-with-comment")]
        public async Task<IActionResult> CancelBookingWithComment(Guid id, [FromBody] CancelWithCommentRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "Invalid user claims." });
            }

            try
            {
                var success = await _bookingService.CancelBookingWithCommentAsync(id, request.Comment, userId);
                if (!success) return NotFound(new { message = "Booking not found." });

                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(userId, "Booking Cancelled by Admin", ip, $"Admin cancelled booking {id}. Reason: {request.Comment}");
                return Ok(new { message = "Booking cancelled with comment successfully." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpPost("trigger-reminders")]
        public async Task<IActionResult> TriggerUpcomingReminders()
        {
            try
            {
                var count = await _bookingService.SendUpcomingBookingRemindersAsync();
                return Ok(new { message = $"Processed upcoming booking reminders. Sent {count} reminder email(s).", count });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpPost("{id}/send-reminder")]
        public async Task<IActionResult> SendReminder(Guid id)
        {
            try
            {
                var success = await _bookingService.SendBookingReminderAsync(id);
                if (!success) return BadRequest(new { message = "Failed to send booking reminder. Booking not found." });
                return Ok(new { message = "24-Hour booking reminder sent successfully!" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }

    public class ReallocateBookingRequest
    {
        public Guid NewVenueId { get; set; }
        public string? Comment { get; set; }
    }

    public class CancelWithCommentRequest
    {
        public string Comment { get; set; } = string.Empty;
    }
}
