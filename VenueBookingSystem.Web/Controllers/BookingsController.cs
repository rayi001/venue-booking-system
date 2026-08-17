using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Web.Models;

namespace VenueBookingSystem.Web.Controllers
{
    public class BookingsController : Controller
    {
        public IActionResult Index()
        {
            return RedirectToAction("MyBookings");
        }

        public IActionResult MyBookings()
        {
            var model = new MyBookingsViewModel();
            return View(model);
        }

        public IActionResult Recurring()
        {
            return View();
        }
    }
}
