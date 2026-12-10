using GrandStay.Models;

namespace GrandStay.Services.Interfaces
{
    public interface IBookingService
    {
        Task<List<Booking>> GetAllAsync();

        Task<Booking?> GetByIdAsync(int id);

        Task<List<Guest>> GetGuestsForDropdownAsync();

        Task<List<Room>> GetRoomsForDropdownAsync(int? selectedRoom = null);

        Task<(bool Success, string? Error)> CreateAsync(Booking booking);

        Task<(bool Success, string? Error)> UpdateAsync(
            int id,
            Booking updatedBooking);

        Task<bool> DeleteAsync(int id);
    }
}