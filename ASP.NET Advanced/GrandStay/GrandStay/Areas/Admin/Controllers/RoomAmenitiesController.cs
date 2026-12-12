using GrandStay.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Administrator")]
    public class RoomAmenitiesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RoomAmenitiesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var roomAmenities = await _context.RoomAmenities
                .Include(ra => ra.Room)
                .Include(ra => ra.Amenity)
                .OrderBy(ra => ra.Room.RoomNumber)
                .ToListAsync();

            return View(roomAmenities);
        }
    }
}