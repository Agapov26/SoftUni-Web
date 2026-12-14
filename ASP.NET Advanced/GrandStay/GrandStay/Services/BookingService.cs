using GrandStay.Data;
using GrandStay.Models;
using GrandStay.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;

        private const int DefaultPageSize = 10;
        private const int MaximumPageSize = 100;

        public BookingService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Booking>> GetAllAsync()
        {
            return await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Guest)
                .Include(b => b.Room)
                    .ThenInclude(r => r.RoomType)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        public async Task<Booking?> GetByIdAsync(int id)
        {
            if (id <= 0)
            {
                return null;
            }

            return await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Guest)
                .Include(b => b.Room)
                    .ThenInclude(r => r.RoomType)
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task<List<Guest>> GetGuestsForDropdownAsync()
        {
            return await _context.Guests
                .AsNoTracking()
                .OrderBy(g => g.LastName)
                .ThenBy(g => g.FirstName)
                .ToListAsync();
        }

        public async Task<List<Room>> GetRoomsForDropdownAsync(
            int? selectedRoom = null)
        {
            return await _context.Rooms
                .AsNoTracking()
                .Where(r => r.IsActive ||
                            (selectedRoom.HasValue &&
                             r.Id == selectedRoom.Value))
                .OrderBy(r => r.RoomNumber)
                .ToListAsync();
        }

        public async Task<List<Room>> GetAllRoomsForFilterAsync()
        {
            return await _context.Rooms
                .AsNoTracking()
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
            pageNumber = Math.Max(pageNumber, 1);

            pageSize = Math.Clamp(
                pageSize,
                1,
                MaximumPageSize);

            var query = _context.Bookings
                .AsNoTracking()
                .Include(b => b.Guest)
                .Include(b => b.Room)
                    .ThenInclude(r => r.RoomType)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                query = query.Where(b =>
                    b.Guest.FirstName.Contains(searchString) ||
                    b.Guest.LastName.Contains(searchString) ||
                    b.Guest.Email.Contains(searchString));
            }

            if (status.HasValue)
            {
                query = query.Where(b => b.Status == status.Value);
            }

            if (roomId.HasValue && roomId.Value > 0)
            {
                query = query.Where(b => b.RoomId == roomId.Value);
            }

            int totalCount = await query.CountAsync();

            int totalPages = Math.Max(
                1,
                (int)Math.Ceiling(totalCount / (double)pageSize));

            pageNumber = Math.Min(pageNumber, totalPages);

            var bookings = await query
                .OrderByDescending(b => b.CreatedAt)
                .ThenByDescending(b => b.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (bookings, totalCount);
        }

        public async Task<(bool Success, string? Error)> CreateAsync(
            Booking booking)
        {
            if (booking == null)
            {
                return (false, "Invalid booking data.");
            }

            booking.CheckIn = booking.CheckIn.Date;
            booking.CheckOut = booking.CheckOut.Date;

            if (booking.CheckOut <= booking.CheckIn)
            {
                return (false,
                    "Check-out date must be after check-in date.");
            }

            if (booking.GuestId <= 0)
            {
                return (false, "Please select a valid guest.");
            }

            if (booking.RoomId <= 0)
            {
                return (false, "Please select a valid room.");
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

            if (room.RoomType == null)
            {
                return (false, "The selected room has no valid room type.");
            }

            bool hasOverlap = await _context.Bookings.AnyAsync(b =>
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

            // New bookings always start with Pending status.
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
            if (updatedBooking == null)
            {
                return (false, "Invalid booking data.");
            }

            if (id <= 0 || id != updatedBooking.Id)
            {
                return (false, "Booking ID mismatch.");
            }

            if (!Enum.IsDefined(
                    typeof(BookingStatus),
                    updatedBooking.Status))
            {
                return (false, "The selected booking status is invalid.");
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

            if (updatedBooking.GuestId <= 0)
            {
                return (false, "Please select a valid guest.");
            }

            if (updatedBooking.RoomId <= 0)
            {
                return (false, "Please select a valid room.");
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

            if (room.RoomType == null)
            {
                return (false, "The selected room has no valid room type.");
            }

            if (updatedBooking.Status != BookingStatus.Cancelled)
            {
                if (!room.IsActive)
                {
                    return (false, "The selected room is not active.");
                }

                bool hasOverlap = await _context.Bookings.AnyAsync(b =>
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

            // Price is always calculated on the server.
            booking.TotalPrice = room.RoomType.BasePrice * nights;

            await _context.SaveChangesAsync();

            return (true, null);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
            {
                return false;
            }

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