using GrandStay.Data;
using GrandStay.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class GuestsController : Controller
    {
        private readonly ApplicationDbContext _context;

        private const int PageSize = 10;

        public GuestsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(
            string? searchString,
            int pageNumber = 1)
        {
            pageNumber = Math.Max(pageNumber, 1);

            var query = _context.Guests
                .AsNoTracking()
                .Include(g => g.Bookings)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                query = query.Where(g =>
                    g.FirstName.Contains(searchString) ||
                    g.LastName.Contains(searchString) ||
                    g.Email.Contains(searchString) ||
                    (g.PhoneNumber != null &&
                     g.PhoneNumber.Contains(searchString)));
            }

            int totalItems = await query.CountAsync();

            int totalPages = (int)Math.Ceiling(
                totalItems / (double)PageSize);

            totalPages = Math.Max(totalPages, 1);

            pageNumber = Math.Clamp(pageNumber, 1, totalPages);

            var guests = await query
                .OrderBy(g => g.LastName)
                .ThenBy(g => g.FirstName)
                .ThenBy(g => g.Id)
                .Skip((pageNumber - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.SearchString = searchString ?? "";
            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(guests);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var guest = await _context.Guests
                .AsNoTracking()
                .Include(g => g.Bookings)
                .FirstOrDefaultAsync(g => g.Id == id.Value);

            if (guest == null)
            {
                return NotFound();
            }

            return View(guest);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("FirstName,LastName,Email,PhoneNumber")]
            Guest guest)
        {
            guest.FirstName = guest.FirstName?.Trim() ?? "";
            guest.LastName = guest.LastName?.Trim() ?? "";
            guest.Email = guest.Email?.Trim() ?? "";
            guest.PhoneNumber = guest.PhoneNumber?.Trim();

            if (!string.IsNullOrWhiteSpace(guest.Email))
            {
                bool emailExists = await _context.Guests
                    .AnyAsync(g => g.Email == guest.Email);

                if (emailExists)
                {
                    ModelState.AddModelError(
                        nameof(Guest.Email),
                        "A guest with this email address already exists.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.Guests.Add(guest);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Guest created successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(guest);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var guest = await _context.Guests
                .FindAsync(id.Value);

            if (guest == null)
            {
                return NotFound();
            }

            return View(guest);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,FirstName,LastName,Email,PhoneNumber")]
            Guest updatedGuest)
        {
            if (id <= 0 || id != updatedGuest.Id)
            {
                return NotFound();
            }

            updatedGuest.FirstName =
                updatedGuest.FirstName?.Trim() ?? "";

            updatedGuest.LastName =
                updatedGuest.LastName?.Trim() ?? "";

            updatedGuest.Email =
                updatedGuest.Email?.Trim() ?? "";

            updatedGuest.PhoneNumber =
                updatedGuest.PhoneNumber?.Trim();

            var existingGuest = await _context.Guests.FindAsync(id);

            if (existingGuest == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(updatedGuest.Email))
            {
                bool emailExists = await _context.Guests
                    .AnyAsync(g =>
                        g.Email == updatedGuest.Email &&
                        g.Id != id);

                if (emailExists)
                {
                    ModelState.AddModelError(
                        nameof(Guest.Email),
                        "A guest with this email address already exists.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(updatedGuest);
            }

            existingGuest.FirstName = updatedGuest.FirstName;
            existingGuest.LastName = updatedGuest.LastName;
            existingGuest.Email = updatedGuest.Email;
            existingGuest.PhoneNumber = updatedGuest.PhoneNumber;

            try
            {
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Guest updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await GuestExistsAsync(id))
                {
                    return NotFound();
                }

                throw;
            }
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var guest = await _context.Guests
                .AsNoTracking()
                .Include(g => g.Bookings)
                .FirstOrDefaultAsync(g => g.Id == id.Value);

            if (guest == null)
            {
                return NotFound();
            }

            return View(guest);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            var guest = await _context.Guests
                .Include(g => g.Bookings)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (guest == null)
            {
                return NotFound();
            }

            if (guest.Bookings.Any())
            {
                TempData["ErrorMessage"] =
                    "This guest cannot be deleted because they have existing bookings.";

                return RedirectToAction(nameof(Index));
            }

            _context.Guests.Remove(guest);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Guest deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> GuestExistsAsync(int id)
        {
            return await _context.Guests
                .AnyAsync(g => g.Id == id);
        }
    }
}