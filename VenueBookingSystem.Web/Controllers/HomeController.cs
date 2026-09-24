using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Web.Models;

namespace VenueBookingSystem.Web.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            var model = new HomeViewModel
            {
                Title = "AIS Venue Booking System - Auckland Institute of Studies"
            };
            return View(model);
        }

        public IActionResult EmailVerified()
        {
            ViewData["Title"] = "Email Verified - AIS Venue Booking System";
            return View();
        }

        public IActionResult EmailVerificationFailed()
        {
            ViewData["Title"] = "Email Verification Failed - AIS Venue Booking System";
            return View();
        }
    }
}
