using GrandStay.Data;
using GrandStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Controllers
{
    public class RoomTypesController : Controller
    {
        private readonly ApplicationDbContext _context;

        private const int PageSize = 10;

        public RoomTypesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index(
            string? searchString,
            int pageNumber = 1)
        {
            pageNumber = Math.Max(pageNumber, 1);

            var query = _context.RoomTypes
                .AsNoTracking()
                .Include(rt => rt.Rooms)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                query = query.Where(rt =>
                    rt.Name.Contains(searchString) ||
                    (rt.Description != null &&
                     rt.Description.Contains(searchString)));
            }

            int totalItems = await query.CountAsync();

            int totalPages = (int)Math.Ceiling(
                totalItems / (double)PageSize);

            totalPages = Math.Max(totalPages, 1);

            pageNumber = Math.Clamp(pageNumber, 1, totalPages);

            var roomTypes = await query
                .OrderBy(rt => rt.Name)
                .ThenBy(rt => rt.Id)
                .Skip((pageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.SearchString = searchString ?? "";
            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(roomTypes);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var roomType = await _context.RoomTypes
                .AsNoTracking()
                .Include(rt => rt.Rooms)
                .FirstOrDefaultAsync(rt => rt.Id == id.Value);

            if (roomType == null)
            {
                return NotFound();
            }

            return View(roomType);
        }

        [Authorize(Roles = "Administrator")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(
            [Bind("Name,Description,BasePrice,MaxOccupancy")]
            RoomType roomType)
        {
            roomType.Name = roomType.Name?.Trim() ?? "";

            if (!string.IsNullOrWhiteSpace(roomType.Name))
            {
                bool nameExists = await _context.RoomTypes
                    .AnyAsync(rt => rt.Name == roomType.Name);

                if (nameExists)
                {
                    ModelState.AddModelError(
                        nameof(RoomType.Name),
                        "A room type with this name already exists.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.RoomTypes.Add(roomType);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Room type created successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(roomType);
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var roomType = await _context.RoomTypes.FindAsync(id.Value);

            if (roomType == null)
            {
                return NotFound();
            }

            return View(roomType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Name,Description,BasePrice,MaxOccupancy")]
            RoomType updatedRoomType)
        {
            if (id <= 0 || id != updatedRoomType.Id)
            {
                return NotFound();
            }

            updatedRoomType.Name =
                updatedRoomType.Name?.Trim() ?? "";

            var existingRoomType = await _context.RoomTypes.FindAsync(id);

            if (existingRoomType == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(updatedRoomType.Name))
            {
                bool nameExists = await _context.RoomTypes
                    .AnyAsync(rt =>
                        rt.Name == updatedRoomType.Name &&
                        rt.Id != id);

                if (nameExists)
                {
                    ModelState.AddModelError(
                        nameof(RoomType.Name),
                        "A room type with this name already exists.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(updatedRoomType);
            }

            existingRoomType.Name = updatedRoomType.Name;
            existingRoomType.Description = updatedRoomType.Description;
            existingRoomType.BasePrice = updatedRoomType.BasePrice;
            existingRoomType.MaxOccupancy = updatedRoomType.MaxOccupancy;

            try
            {
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Room type updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await RoomTypeExistsAsync(id))
                {
                    return NotFound();
                }

                throw;
            }
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var roomType = await _context.RoomTypes
                .AsNoTracking()
                .Include(rt => rt.Rooms)
                .FirstOrDefaultAsync(rt => rt.Id == id.Value);

            if (roomType == null)
            {
                return NotFound();
            }

            return View(roomType);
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

            var roomType = await _context.RoomTypes
                .Include(rt => rt.Rooms)
                .FirstOrDefaultAsync(rt => rt.Id == id);

            if (roomType == null)
            {
                return NotFound();
            }

            if (roomType.Rooms.Any())
            {
                TempData["ErrorMessage"] =
                    "This room type cannot be deleted because it is assigned to existing rooms.";

                return RedirectToAction(nameof(Index));
            }

            _context.RoomTypes.Remove(roomType);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Room type deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> RoomTypeExistsAsync(int id)
        {
            return await _context.RoomTypes
                .AnyAsync(rt => rt.Id == id);
        }
    }
}