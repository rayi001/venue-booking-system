using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Web.Models;

namespace VenueBookingSystem.Web.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return RedirectToAction("Dashboard");
        }

        public IActionResult Dashboard()
        {
            var model = new AdminDashboardViewModel();
            return View(model);
        }

        public IActionResult UtilizationReport()
        {
            var model = new AdminDashboardViewModel();
            return View(model);
        }

        public IActionResult RoomCatalog()
        {
            return View();
        }
    }
}
