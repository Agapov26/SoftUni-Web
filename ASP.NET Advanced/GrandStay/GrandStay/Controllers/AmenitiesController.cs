using GrandStay.Data;
using GrandStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Controllers
{
    public class AmenitiesController : Controller
    {
        private readonly ApplicationDbContext _context;

        private const int PageSize = 10;

        public AmenitiesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index(
            string? searchString,
            int pageNumber = 1)
        {
            pageNumber = Math.Max(pageNumber, 1);

            var query = _context.Amenities
                .AsNoTracking()
                .Include(a => a.RoomAmenities)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                query = query.Where(a =>
                    a.Name.Contains(searchString) ||
                    (a.Description != null &&
                     a.Description.Contains(searchString)));
            }

            int totalItems = await query.CountAsync();

            int totalPages = (int)Math.Ceiling(
                totalItems / (double)PageSize);

            totalPages = Math.Max(totalPages, 1);

            pageNumber = Math.Clamp(pageNumber, 1, totalPages);

            var amenities = await query
                .OrderBy(a => a.Name)
                .ThenBy(a => a.Id)
                .Skip((pageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.SearchString = searchString ?? "";
            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(amenities);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var amenity = await _context.Amenities
                .AsNoTracking()
                .Include(a => a.RoomAmenities)
                .FirstOrDefaultAsync(a => a.Id == id.Value);

            if (amenity == null)
            {
                return NotFound();
            }

            return View(amenity);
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
            [Bind("Name,Description")]
            Amenity amenity)
        {
            amenity.Name = amenity.Name?.Trim() ?? "";

            if (!string.IsNullOrWhiteSpace(amenity.Name))
            {
                bool nameExists = await _context.Amenities
                    .AnyAsync(a => a.Name == amenity.Name);

                if (nameExists)
                {
                    ModelState.AddModelError(
                        nameof(Amenity.Name),
                        "An amenity with this name already exists.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.Amenities.Add(amenity);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Amenity created successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(amenity);
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var amenity = await _context.Amenities.FindAsync(id.Value);

            if (amenity == null)
            {
                return NotFound();
            }

            return View(amenity);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Name,Description")]
            Amenity updatedAmenity)
        {
            if (id <= 0 || id != updatedAmenity.Id)
            {
                return NotFound();
            }

            updatedAmenity.Name =
                updatedAmenity.Name?.Trim() ?? "";

            var existingAmenity = await _context.Amenities.FindAsync(id);

            if (existingAmenity == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(updatedAmenity.Name))
            {
                bool nameExists = await _context.Amenities
                    .AnyAsync(a =>
                        a.Name == updatedAmenity.Name &&
                        a.Id != id);

                if (nameExists)
                {
                    ModelState.AddModelError(
                        nameof(Amenity.Name),
                        "An amenity with this name already exists.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(updatedAmenity);
            }

            existingAmenity.Name = updatedAmenity.Name;
            existingAmenity.Description = updatedAmenity.Description;

            try
            {
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Amenity updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await AmenityExistsAsync(id))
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

            var amenity = await _context.Amenities
                .AsNoTracking()
                .Include(a => a.RoomAmenities)
                .FirstOrDefaultAsync(a => a.Id == id.Value);

            if (amenity == null)
            {
                return NotFound();
            }

            return View(amenity);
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

            var amenity = await _context.Amenities
                .Include(a => a.RoomAmenities)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (amenity == null)
            {
                return NotFound();
            }

            if (amenity.RoomAmenities.Any())
            {
                TempData["ErrorMessage"] =
                    "This amenity cannot be deleted because it is assigned to existing rooms.";

                return RedirectToAction(nameof(Index));
            }

            _context.Amenities.Remove(amenity);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Amenity deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> AmenityExistsAsync(int id)
        {
            return await _context.Amenities
                .AnyAsync(a => a.Id == id);
        }
    }
}