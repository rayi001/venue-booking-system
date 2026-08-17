using System;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Web.Models;

namespace VenueBookingSystem.Web.Controllers
{
    public class VenuesController : Controller
    {
        public IActionResult Index(string? search, int? minCapacity, string? roomType)
        {
            var model = new VenueCatalogViewModel
            {
                SearchQuery = search,
                MinCapacity = minCapacity,
                RoomType = roomType
            };
            return View(model);
        }

        public IActionResult Details(Guid id)
        {
            ViewBag.VenueId = id;
            return View();
        }
    }
}
