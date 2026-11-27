using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Web.Models;

namespace VenueBookingSystem.Web.Controllers
{
    [Authorize(Policy = "AdministratorOnly")]
    public class AdminController : Controller
    {
        private readonly IBookingService _bookingService;
        private readonly IVenueService _venueService;
        private readonly IUserService _userService;
        private readonly IAuditLogService _auditLogService;
        private readonly IDocumentTypeService _documentTypeService;

        public AdminController(
            IBookingService bookingService,
            IVenueService venueService,
            IUserService userService,
            IAuditLogService auditLogService,
            IDocumentTypeService documentTypeService)
        {
            _bookingService = bookingService;
            _venueService = venueService;
            _userService = userService;
            _auditLogService = auditLogService;
            _documentTypeService = documentTypeService;
        }

        public IActionResult Index()
        {
            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> Dashboard()
        {
            var model = new AdminDashboardViewModel();
            try
            {
                var bookings = await _bookingService.GetAllBookingsAsync();
                model.AllBookings = bookings.ToList();
                model.PendingBookings = bookings.Where(b => b.Status == "Pending").ToList();

                var venues = await _venueService.GetVenuesAsync(null);
                model.Venues = venues.ToList();

                var users = await _userService.GetAllUsersAsync();
                model.Users = users.ToList();

                var docTypes = await _documentTypeService.GetAllDocumentTypesAsync();
                model.DocumentTypes = docTypes.ToList();

                var auditLogs = await _auditLogService.GetLogsAsync(50);
                model.AuditLogs = auditLogs.ToList();

                model.Stats = await _bookingService.GetStatisticsAsync();
                model.UtilizationReport = await _bookingService.GetUtilizationReportAsync();
            }
            catch
            {
                // Fallback graceful model initialization
            }

            return View(model);
        }

        public async Task<IActionResult> UtilizationReport()
        {
            var model = new AdminDashboardViewModel();
            try
            {
                model.UtilizationReport = await _bookingService.GetUtilizationReportAsync();
            }
            catch
            {
            }
            return View(model);
        }

        public async Task<IActionResult> RoomCatalog()
        {
            var venues = await _venueService.GetVenuesAsync(null);
            return View(venues);
        }
    }
}
