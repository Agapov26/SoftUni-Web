using GrandStay.Data;
using GrandStay.Models;
using GrandStay.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;

        public BookingService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Booking>> GetAllAsync()
        {
            return await _context.Bookings
                .Include(b => b.Guest)
                .Include(b => b.Room)
                    .ThenInclude(r => r.RoomType)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        public async Task<Booking?> GetByIdAsync(int id)
        {
            return await _context.Bookings
                .Include(b => b.Guest)
                .Include(b => b.Room)
                    .ThenInclude(r => r.RoomType)
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task<List<Guest>> GetGuestsForDropdownAsync()
        {
            return await _context.Guests
                .OrderBy(g => g.LastName)
                .ThenBy(g => g.FirstName)
                .ToListAsync();
        }

        public async Task<List<Room>> GetRoomsForDropdownAsync(
            int? selectedRoom = null)
        {
            return await _context.Rooms
                .Where(r => r.IsActive ||
                            (selectedRoom.HasValue &&
                             r.Id == selectedRoom.Value))
                .OrderBy(r => r.RoomNumber)
                .ToListAsync();
        }

        public async Task<List<Room>> GetAllRoomsForFilterAsync()
        {
            return await _context.Rooms
                .OrderBy(r => r.RoomNumber)
                .ToListAsync();
        }

        public async Task<(List<Booking> Bookings, int TotalCount)> GetFilteredAsync(
            string? searchString,
            BookingStatus? status,
            int? roomId,
            int pageNumber,
            int pageSize)
        {
            var query = _context.Bookings
                .Include(b => b.Guest)
                .Include(b => b.Room)
                    .ThenInclude(r => r.RoomType)
                .AsQueryable();

            // Search by guest name, surname or email.
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                query = query.Where(b =>
                    b.Guest.FirstName.Contains(searchString) ||
                    b.Guest.LastName.Contains(searchString) ||
                    b.Guest.Email.Contains(searchString));
            }

            // Filter by booking status.
            if (status.HasValue)
            {
                query = query.Where(b => b.Status == status.Value);
            }

            // Filter by room.
            if (roomId.HasValue)
            {
                query = query.Where(b => b.RoomId == roomId.Value);
            }

            int totalCount = await query.CountAsync();

            var bookings = await query
                .OrderByDescending(b => b.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (bookings, totalCount);
        }

        public async Task<(bool Success, string? Error)> CreateAsync(
            Booking booking)
        {
            booking.CheckIn = booking.CheckIn.Date;
            booking.CheckOut = booking.CheckOut.Date;

            if (booking.CheckOut <= booking.CheckIn)
            {
                return (false,
                    "Check-out date must be after check-in date.");
            }

            var guestExists = await _context.Guests
                .AnyAsync(g => g.Id == booking.GuestId);

            if (!guestExists)
            {
                return (false, "The selected guest does not exist.");
            }

            var room = await _context.Rooms
                .Include(r => r.RoomType)
                .FirstOrDefaultAsync(r => r.Id == booking.RoomId);

            if (room == null)
            {
                return (false, "The selected room does not exist.");
            }

            if (!room.IsActive)
            {
                return (false, "The selected room is not active.");
            }

            var hasOverlap = await _context.Bookings.AnyAsync(b =>
                b.RoomId == booking.RoomId &&
                b.Status != BookingStatus.Cancelled &&
                b.CheckIn < booking.CheckOut &&
                b.CheckOut > booking.CheckIn);

            if (hasOverlap)
            {
                return (false,
                    "The selected room is already booked for these dates.");
            }

            int nights = (booking.CheckOut - booking.CheckIn).Days;

            booking.TotalPrice = room.RoomType.BasePrice * nights;
            booking.Status = BookingStatus.Pending;
            booking.CreatedAt = DateTime.UtcNow;

            _context.Bookings.Add(booking);

            await _context.SaveChangesAsync();

            return (true, null);
        }

        public async Task<(bool Success, string? Error)> UpdateAsync(
            int id,
            Booking updatedBooking)
        {
            if (id != updatedBooking.Id)
            {
                return (false, "Booking ID mismatch.");
            }

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return (false, "Booking was not found.");
            }

            updatedBooking.CheckIn = updatedBooking.CheckIn.Date;
            updatedBooking.CheckOut = updatedBooking.CheckOut.Date;

            if (updatedBooking.CheckOut <= updatedBooking.CheckIn)
            {
                return (false,
                    "Check-out date must be after check-in date.");
            }

            var guestExists = await _context.Guests
                .AnyAsync(g => g.Id == updatedBooking.GuestId);

            if (!guestExists)
            {
                return (false, "The selected guest does not exist.");
            }

            var room = await _context.Rooms
                .Include(r => r.RoomType)
                .FirstOrDefaultAsync(r => r.Id == updatedBooking.RoomId);

            if (room == null)
            {
                return (false, "The selected room does not exist.");
            }

            if (updatedBooking.Status != BookingStatus.Cancelled)
            {
                if (!room.IsActive)
                {
                    return (false, "The selected room is not active.");
                }

                var hasOverlap = await _context.Bookings.AnyAsync(b =>
                    b.Id != id &&
                    b.RoomId == updatedBooking.RoomId &&
                    b.Status != BookingStatus.Cancelled &&
                    b.CheckIn < updatedBooking.CheckOut &&
                    b.CheckOut > updatedBooking.CheckIn);

                if (hasOverlap)
                {
                    return (false,
                        "The selected room is already booked for these dates.");
                }
            }

            int nights = (updatedBooking.CheckOut -
                          updatedBooking.CheckIn).Days;

            booking.GuestId = updatedBooking.GuestId;
            booking.RoomId = updatedBooking.RoomId;
            booking.CheckIn = updatedBooking.CheckIn;
            booking.CheckOut = updatedBooking.CheckOut;
            booking.Status = updatedBooking.Status;
            booking.TotalPrice = room.RoomType.BasePrice * nights;

            await _context.SaveChangesAsync();

            return (true, null);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return false;
            }

            _context.Bookings.Remove(booking);

            await _context.SaveChangesAsync();

            return true;
        }
    }
}