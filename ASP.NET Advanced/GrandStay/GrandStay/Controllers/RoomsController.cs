using GrandStay.Data;
using GrandStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Controllers
{
    public class RoomsController : Controller
    {
        private readonly ApplicationDbContext _context;

        private const int PageSize = 10;

        public RoomsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index(
            string? searchString,
            int? roomTypeId,
            bool? isActive,
            int pageNumber = 1)
        {
            pageNumber = Math.Max(pageNumber, 1);

            if (roomTypeId.HasValue && roomTypeId.Value <= 0)
            {
                roomTypeId = null;
            }

            var query = _context.Rooms
                .AsNoTracking()
                .Include(r => r.RoomType)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                query = query.Where(r =>
                    r.RoomNumber.Contains(searchString) ||
                    r.Description.Contains(searchString));
            }

            if (roomTypeId.HasValue)
            {
                query = query.Where(r =>
                    r.RoomTypeId == roomTypeId.Value);
            }

            if (isActive.HasValue)
            {
                query = query.Where(r =>
                    r.IsActive == isActive.Value);
            }

            ViewBag.TotalRooms = await _context.Rooms.CountAsync();

            ViewBag.ActiveRooms = await _context.Rooms
                .CountAsync(r => r.IsActive);

            ViewBag.InactiveRooms = await _context.Rooms
                .CountAsync(r => !r.IsActive);

            var roomTypes = await _context.RoomTypes
                .AsNoTracking()
                .OrderBy(rt => rt.Name)
                .ToListAsync();

            ViewBag.RoomTypes = new SelectList(
                roomTypes,
                "Id",
                "Name",
                roomTypeId);

            ViewBag.SearchString = searchString;
            ViewBag.SelectedRoomType = roomTypeId;
            ViewBag.SelectedIsActive = isActive?.ToString() ?? "";

            var totalItems = await query.CountAsync();

            var totalPages = (int)Math.Ceiling(
                totalItems / (double)PageSize);

            totalPages = Math.Max(totalPages, 1);

            pageNumber = Math.Clamp(pageNumber, 1, totalPages);

            var rooms = await query
                .OrderBy(r => r.RoomNumber)
                .ThenBy(r => r.Id)
                .Skip((pageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;
            ViewBag.PageSize = PageSize;

            return View(rooms);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var room = await _context.Rooms
                .AsNoTracking()
                .Include(r => r.RoomType)
                .FirstOrDefaultAsync(r => r.Id == id.Value);

            if (room == null)
            {
                return NotFound();
            }

            return View(room);
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create()
        {
            await PopulateRoomTypesAsync();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(
            [Bind("RoomNumber,Description,ImageUrl,RoomTypeId,IsActive")]
            Room room)
        {
            ModelState.Remove(nameof(Room.RoomType));

            if (room.RoomTypeId <= 0 ||
                !await _context.RoomTypes.AnyAsync(
                    rt => rt.Id == room.RoomTypeId))
            {
                ModelState.AddModelError(
                    nameof(Room.RoomTypeId),
                    "Please select a valid room type.");
            }

            if (!string.IsNullOrWhiteSpace(room.RoomNumber))
            {
                string roomNumber = room.RoomNumber.Trim();

                bool roomNumberExists = await _context.Rooms
                    .AnyAsync(r => r.RoomNumber == roomNumber);

                if (roomNumberExists)
                {
                    ModelState.AddModelError(
                        nameof(Room.RoomNumber),
                        "A room with this number already exists.");
                }
                else
                {
                    room.RoomNumber = roomNumber;
                }
            }

            if (ModelState.IsValid)
            {
                _context.Rooms.Add(room);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Room created successfully.";

                return RedirectToAction(nameof(Index));
            }

            await PopulateRoomTypesAsync(room.RoomTypeId);

            return View(room);
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var room = await _context.Rooms.FindAsync(id.Value);

            if (room == null)
            {
                return NotFound();
            }

            await PopulateRoomTypesAsync(room.RoomTypeId);

            return View(room);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,RoomNumber,Description,ImageUrl,RoomTypeId,IsActive")]
            Room updatedRoom)
        {
            if (id <= 0 || id != updatedRoom.Id)
            {
                return NotFound();
            }

            ModelState.Remove(nameof(Room.RoomType));

            var existingRoom = await _context.Rooms.FindAsync(id);

            if (existingRoom == null)
            {
                return NotFound();
            }

            if (updatedRoom.RoomTypeId <= 0 ||
                !await _context.RoomTypes.AnyAsync(
                    rt => rt.Id == updatedRoom.RoomTypeId))
            {
                ModelState.AddModelError(
                    nameof(Room.RoomTypeId),
                    "Please select a valid room type.");
            }

            if (!string.IsNullOrWhiteSpace(updatedRoom.RoomNumber))
            {
                string roomNumber = updatedRoom.RoomNumber.Trim();

                bool roomNumberExists = await _context.Rooms
                    .AnyAsync(r =>
                        r.RoomNumber == roomNumber &&
                        r.Id != id);

                if (roomNumberExists)
                {
                    ModelState.AddModelError(
                        nameof(Room.RoomNumber),
                        "A room with this number already exists.");
                }
                else
                {
                    updatedRoom.RoomNumber = roomNumber;
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateRoomTypesAsync(updatedRoom.RoomTypeId);

                return View(updatedRoom);
            }

            existingRoom.RoomNumber = updatedRoom.RoomNumber;
            existingRoom.Description = updatedRoom.Description;
            existingRoom.ImageUrl = updatedRoom.ImageUrl;
            existingRoom.RoomTypeId = updatedRoom.RoomTypeId;
            existingRoom.IsActive = updatedRoom.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Room updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var room = await _context.Rooms
                .AsNoTracking()
                .Include(r => r.RoomType)
                .FirstOrDefaultAsync(r => r.Id == id.Value);

            if (room == null)
            {
                return NotFound();
            }

            return View(room);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            var room = await _context.Rooms
                .Include(r => r.Bookings)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (room == null)
            {
                return NotFound();
            }

            if (room.Bookings.Any())
            {
                TempData["ErrorMessage"] =
                    "This room cannot be deleted because it has existing bookings.";

                return RedirectToAction(nameof(Index));
            }

            _context.Rooms.Remove(room);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Room deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateRoomTypesAsync(
            int? selectedRoomType = null)
        {
            var roomTypes = await _context.RoomTypes
                .AsNoTracking()
                .OrderBy(rt => rt.Name)
                .ToListAsync();

            ViewBag.RoomTypeId = new SelectList(
                roomTypes,
                "Id",
                "Name",
                selectedRoomType);
        }
    }
}