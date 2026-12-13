using GrandStay.Data;
using GrandStay.Models;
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

        public async Task<IActionResult> Index(
            string? searchString,
            int pageNumber = 1)
        {
            var query = _context.Amenities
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
                .Skip((pageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.SearchString = searchString ?? "";
            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(amenities);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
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

            return View(amenity);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Description")] Amenity amenity)
        {
            if (ModelState.IsValid)
            {
                _context.Add(amenity);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Amenity created successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(amenity);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var amenity = await _context.Amenities.FindAsync(id);

            if (amenity == null)
            {
                return NotFound();
            }

            return View(amenity);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Name,Description")] Amenity amenity)
        {
            if (id != amenity.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(amenity);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Amenity updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AmenityExists(amenity.Id))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            return View(amenity);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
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

            return View(amenity);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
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

            TempData["SuccessMessage"] = "Amenity deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        private bool AmenityExists(int id)
        {
            return _context.Amenities.Any(e => e.Id == id);
        }
    }
}