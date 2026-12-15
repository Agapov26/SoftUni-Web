using GrandStay.Data;
using GrandStay.Models;
using GrandStay.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class RoomAmenitiesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RoomAmenitiesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Manage(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var viewModel = await GetManageViewModelAsync(id.Value);

            if (viewModel == null)
            {
                return NotFound();
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Manage(
            int id,
            List<int> selectedAmenityIds)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            var room = await _context.Rooms
                .Include(r => r.RoomAmenities)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (room == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The submitted data is invalid.");

                return await ReturnManageViewAsync(
                    id,
                    selectedAmenityIds);
            }

            selectedAmenityIds ??= new List<int>();

            if (selectedAmenityIds.Any(amenityId => amenityId <= 0))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "One or more selected amenities are invalid.");

                return await ReturnManageViewAsync(
                    id,
                    selectedAmenityIds);
            }

            var distinctAmenityIds = selectedAmenityIds
                .Distinct()
                .ToList();

            var validAmenityIds = await _context.Amenities
                .Where(a => distinctAmenityIds.Contains(a.Id))
                .Select(a => a.Id)
                .ToListAsync();

            if (validAmenityIds.Count != distinctAmenityIds.Count)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "One or more selected amenities do not exist.");

                return await ReturnManageViewAsync(
                    id,
                    selectedAmenityIds);
            }

            room.RoomAmenities.Clear();

            foreach (var amenityId in distinctAmenityIds)
            {
                room.RoomAmenities.Add(new RoomAmenity
                {
                    RoomId = room.Id,
                    AmenityId = amenityId
                });
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Room amenities updated successfully.";

            return RedirectToAction(nameof(Manage), new { id });
        }

        private async Task<RoomAmenitiesViewModel?> GetManageViewModelAsync(
            int roomId)
        {
            var room = await _context.Rooms
                .AsNoTracking()
                .Include(r => r.RoomType)
                .Include(r => r.RoomAmenities)
                    .ThenInclude(ra => ra.Amenity)
                .FirstOrDefaultAsync(r => r.Id == roomId);

            if (room == null)
            {
                return null;
            }

            var availableAmenities = await _context.Amenities
                .AsNoTracking()
                .OrderBy(a => a.Name)
                .ToListAsync();

            return new RoomAmenitiesViewModel
            {
                Room = room,
                AvailableAmenities = availableAmenities,
                SelectedAmenityIds = room.RoomAmenities
                    .Select(ra => ra.AmenityId)
                    .ToList()
            };
        }

        private async Task<IActionResult> ReturnManageViewAsync(
            int roomId,
            List<int>? selectedAmenityIds)
        {
            var viewModel = await GetManageViewModelAsync(roomId);

            if (viewModel == null)
            {
                return NotFound();
            }

            viewModel.SelectedAmenityIds = selectedAmenityIds?
                .Where(id => id > 0)
                .Distinct()
                .ToList() ?? new List<int>();

            return View("Manage", viewModel);
        }
    }
}