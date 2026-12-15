using GrandStay.Models;
using GrandStay.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GrandStay.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class BookingsController : Controller
    {
        private readonly IBookingService _bookingService;

        private const int PageSize = 10;

        public BookingsController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        public async Task<IActionResult> Index(
            string? searchString,
            BookingStatus? status,
            int? roomId,
            int pageNumber = 1)
        {
            pageNumber = Math.Max(pageNumber, 1);

            if (status.HasValue &&
                !Enum.IsDefined(typeof(BookingStatus), status.Value))
            {
                status = null;
            }

            if (roomId.HasValue && roomId.Value <= 0)
            {
                roomId = null;
            }

            var result = await _bookingService.GetFilteredAsync(
                searchString,
                status,
                roomId,
                pageNumber,
                PageSize);

            int totalPages = (int)Math.Ceiling(
                result.TotalCount / (double)PageSize);

            totalPages = Math.Max(totalPages, 1);
            pageNumber = Math.Min(pageNumber, totalPages);

            if (result.Bookings.Count == 0 &&
                result.TotalCount > 0)
            {
                pageNumber = totalPages;

                result = await _bookingService.GetFilteredAsync(
                    searchString,
                    status,
                    roomId,
                    pageNumber,
                    PageSize);
            }

            var rooms = await _bookingService.GetAllRoomsForFilterAsync();

            ViewBag.Rooms = new SelectList(
                rooms,
                "Id",
                "RoomNumber",
                roomId);

            ViewBag.SearchString = searchString ?? "";
            ViewBag.SelectedStatus = status?.ToString() ?? "";
            ViewBag.SelectedRoomId = roomId?.ToString() ?? "";

            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = result.TotalCount;

            return View(result.Bookings);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var booking = await _bookingService.GetByIdAsync(id.Value);

            if (booking == null)
            {
                return NotFound();
            }

            return View(booking);
        }

        public async Task<IActionResult> Create()
        {
            await PopulateDropdownsAsync();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("GuestId,RoomId,CheckIn,CheckOut")]
            Booking booking)
        {
            ModelState.Remove(nameof(Booking.TotalPrice));
            ModelState.Remove(nameof(Booking.Guest));
            ModelState.Remove(nameof(Booking.Room));

            if (ModelState.IsValid)
            {
                var result = await _bookingService.CreateAsync(booking);

                if (result.Success)
                {
                    TempData["SuccessMessage"] =
                        "Booking created successfully.";

                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "The booking could not be created.");
            }

            await PopulateDropdownsAsync(
                booking.GuestId,
                booking.RoomId);

            return View(booking);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var booking = await _bookingService.GetByIdAsync(id.Value);

            if (booking == null)
            {
                return NotFound();
            }

            await PopulateDropdownsAsync(
                booking.GuestId,
                booking.RoomId,
                booking.Status);

            return View(booking);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,GuestId,RoomId,CheckIn,CheckOut,Status")]
            Booking updatedBooking)
        {
            if (id <= 0 || id != updatedBooking.Id)
            {
                return NotFound();
            }

            ModelState.Remove(nameof(Booking.TotalPrice));
            ModelState.Remove(nameof(Booking.Guest));
            ModelState.Remove(nameof(Booking.Room));

            var existingBooking = await _bookingService.GetByIdAsync(id);

            if (existingBooking == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var result = await _bookingService.UpdateAsync(
                    id,
                    updatedBooking);

                if (result.Success)
                {
                    TempData["SuccessMessage"] =
                        "Booking updated successfully.";

                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.Error ?? "The booking could not be updated.");
            }

            await PopulateDropdownsAsync(
                updatedBooking.GuestId,
                updatedBooking.RoomId,
                updatedBooking.Status);

            return View(updatedBooking);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || id.Value <= 0)
            {
                return NotFound();
            }

            var booking = await _bookingService.GetByIdAsync(id.Value);

            if (booking == null)
            {
                return NotFound();
            }

            return View(booking);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            bool deleted = await _bookingService.DeleteAsync(id);

            if (!deleted)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] =
                "Booking deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdownsAsync(
            int? selectedGuest = null,
            int? selectedRoom = null,
            BookingStatus selectedStatus = BookingStatus.Pending)
        {
            var guests = await _bookingService.GetGuestsForDropdownAsync();

            var rooms = await _bookingService.GetRoomsForDropdownAsync(
                selectedRoom);

            ViewBag.GuestId = new SelectList(
                guests,
                "Id",
                "Email",
                selectedGuest);

            ViewBag.RoomId = new SelectList(
                rooms,
                "Id",
                "RoomNumber",
                selectedRoom);

            ViewBag.Status = new SelectList(
                Enum.GetValues<BookingStatus>()
                    .Select(s => new
                    {
                        Id = s,
                        Name = s.ToString()
                    }),
                "Id",
                "Name",
                selectedStatus);
        }
    }
}