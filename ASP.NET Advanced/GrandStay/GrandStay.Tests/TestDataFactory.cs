using GrandStay.Data;
using GrandStay.Models;

namespace GrandStay.Tests
{
    public static class TestDataFactory
    {
        public static async Task<(
            Guest Guest,
            Guest SecondGuest,
            RoomType RoomType,
            Room Room,
            Room SecondRoom)> SeedBasicDataAsync(
                ApplicationDbContext context)
        {
            var guest = new Guest
            {
                FirstName = "John",
                LastName = "Smith",
                Email = "john.smith@example.com",
                PhoneNumber = "+359888111222"
            };

            var secondGuest = new Guest
            {
                FirstName = "Emma",
                LastName = "Johnson",
                Email = "emma.johnson@example.com",
                PhoneNumber = "+359888333444"
            };

            var roomType = new RoomType
            {
                Name = "Double",
                Description = "Double room for testing",
                BasePrice = 100m,
                MaxOccupancy = 2
            };

            var room = new Room
            {
                RoomNumber = "101",
                Description = "Test room 101",
                RoomType = roomType,
                IsActive = true
            };

            var secondRoom = new Room
            {
                RoomNumber = "102",
                Description = "Test room 102",
                RoomType = roomType,
                IsActive = true
            };

            context.Guests.AddRange(guest, secondGuest);
            context.RoomTypes.Add(roomType);
            context.Rooms.AddRange(room, secondRoom);

            await context.SaveChangesAsync();

            return (
                guest,
                secondGuest,
                roomType,
                room,
                secondRoom);
        }
    }
}