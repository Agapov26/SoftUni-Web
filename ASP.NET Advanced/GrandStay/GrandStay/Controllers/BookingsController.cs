using GrandStay.Models;
using GrandStay.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GrandStay.Controllers
{
    public class BookingsController : Controller
    {
        private readonly IBookingService _bookingService;

        public BookingsController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        public async Task<IActionResult> Index()
        {
            var bookings = await _bookingService.GetAllAsync();

            return View(bookings);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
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

        // GET: Bookings/Create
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

                ModelState.AddModelError(string.Empty, result.Error!);
            }

            await PopulateDropdownsAsync(
                booking.GuestId,
                booking.RoomId);

            return View(booking);
        }

        // GET: Bookings/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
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
            if (id != updatedBooking.Id)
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

                ModelState.AddModelError(string.Empty, result.Error!);
            }

            await PopulateDropdownsAsync(
                updatedBooking.GuestId,
                updatedBooking.RoomId,
                updatedBooking.Status);

            return View(updatedBooking);
        }

        // GET: Bookings/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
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