using GrandStay.Models;
using GrandStay.Services;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Tests
{
    public class BookingServiceUpdateDeleteTests
    {
        private static readonly DateTime CheckIn =
            new DateTime(2026, 12, 20);

        private static Booking CreateBooking(
            int guestId,
            int roomId,
            DateTime? checkIn = null,
            DateTime? checkOut = null)
        {
            return new Booking
            {
                GuestId = guestId,
                RoomId = roomId,
                CheckIn = checkIn ?? CheckIn,
                CheckOut = checkOut ?? CheckIn.AddDays(3),
                TotalPrice = 300m,
                Status = BookingStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };
        }

        private static async Task<Booking> AddBookingAsync(
            GrandStay.Data.ApplicationDbContext context,
            int guestId,
            int roomId,
            DateTime? checkIn = null,
            DateTime? checkOut = null,
            BookingStatus status = BookingStatus.Pending)
        {
            var booking = CreateBooking(
                guestId,
                roomId,
                checkIn,
                checkOut);

            booking.Status = status;

            context.Bookings.Add(booking);
            await context.SaveChangesAsync();

            return booking;
        }

        [Fact]
        public async Task UpdateAsync_ValidBooking_UpdatesSuccessfully()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var existing = await AddBookingAsync(
                context,
                data.Guest.Id,
                data.Room.Id);

            var updated = new Booking
            {
                Id = existing.Id,
                GuestId = data.SecondGuest.Id,
                RoomId = data.SecondRoom.Id,
                CheckIn = CheckIn.AddDays(5),
                CheckOut = CheckIn.AddDays(9),
                Status = BookingStatus.Confirmed
            };

            var result = await service.UpdateAsync(existing.Id, updated);

            Assert.True(result.Success);
            Assert.Null(result.Error);

            var saved = await context.Bookings
                .AsNoTracking()
                .SingleAsync(b => b.Id == existing.Id);

            Assert.Equal(data.SecondGuest.Id, saved.GuestId);
            Assert.Equal(data.SecondRoom.Id, saved.RoomId);
            Assert.Equal(CheckIn.AddDays(5), saved.CheckIn);
            Assert.Equal(CheckIn.AddDays(9), saved.CheckOut);
            Assert.Equal(BookingStatus.Confirmed, saved.Status);
            Assert.Equal(400m, saved.TotalPrice);
        }

        [Fact]
        public async Task UpdateAsync_NullBooking_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var service = new BookingService(context);

            var result = await service.UpdateAsync(1, null!);

            Assert.False(result.Success);
            Assert.Equal("Invalid booking data.", result.Error);
        }

        [Fact]
        public async Task UpdateAsync_InvalidId_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var updated = CreateBooking(data.Guest.Id, data.Room.Id);

            var result = await service.UpdateAsync(0, updated);

            Assert.False(result.Success);
            Assert.Equal("Booking ID mismatch.", result.Error);
        }

        [Fact]
        public async Task UpdateAsync_IdMismatch_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var updated = CreateBooking(data.Guest.Id, data.Room.Id);
            updated.Id = 2;

            var result = await service.UpdateAsync(1, updated);

            Assert.False(result.Success);
            Assert.Equal("Booking ID mismatch.", result.Error);
        }

        [Fact]
        public async Task UpdateAsync_InvalidStatus_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var existing = await AddBookingAsync(
                context,
                data.Guest.Id,
                data.Room.Id);

            var updated = CreateBooking(data.Guest.Id, data.Room.Id);
            updated.Id = existing.Id;
            updated.Status = (BookingStatus)999;

            var result = await service.UpdateAsync(existing.Id, updated);

            Assert.False(result.Success);
            Assert.Equal(
                "The selected booking status is invalid.",
                result.Error);
        }

        [Fact]
        public async Task UpdateAsync_NonExistingBooking_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var updated = CreateBooking(data.Guest.Id, data.Room.Id);
            updated.Id = 999;

            var result = await service.UpdateAsync(999, updated);

            Assert.False(result.Success);
            Assert.Equal("Booking was not found.", result.Error);
        }

        [Fact]
        public async Task UpdateAsync_InvalidDates_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var existing = await AddBookingAsync(
                context,
                data.Guest.Id,
                data.Room.Id);

            var updated = CreateBooking(
                data.Guest.Id,
                data.Room.Id,
                CheckIn,
                CheckIn);

            updated.Id = existing.Id;

            var result = await service.UpdateAsync(existing.Id, updated);

            Assert.False(result.Success);
            Assert.Equal(
                "Check-out date must be after check-in date.",
                result.Error);
        }

        [Fact]
        public async Task UpdateAsync_NonExistingGuest_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var existing = await AddBookingAsync(
                context,
                data.Guest.Id,
                data.Room.Id);

            var updated = CreateBooking(999, data.Room.Id);
            updated.Id = existing.Id;

            var result = await service.UpdateAsync(existing.Id, updated);

            Assert.False(result.Success);
            Assert.Equal(
                "The selected guest does not exist.",
                result.Error);
        }

        [Fact]
        public async Task UpdateAsync_NonExistingRoom_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var existing = await AddBookingAsync(
                context,
                data.Guest.Id,
                data.Room.Id);

            var updated = CreateBooking(data.Guest.Id, 999);
            updated.Id = existing.Id;

            var result = await service.UpdateAsync(existing.Id, updated);

            Assert.False(result.Success);
            Assert.Equal(
                "The selected room does not exist.",
                result.Error);
        }

        [Fact]
        public async Task UpdateAsync_OverlappingBooking_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var existing = await AddBookingAsync(
                context,
                data.Guest.Id,
                data.Room.Id);

            await AddBookingAsync(
                context,
                data.SecondGuest.Id,
                data.SecondRoom.Id);

            var updated = CreateBooking(
                data.Guest.Id,
                data.SecondRoom.Id);

            updated.Id = existing.Id;

            var result = await service.UpdateAsync(existing.Id, updated);

            Assert.False(result.Success);
            Assert.Equal(
                "The selected room is already booked for these dates.",
                result.Error);
        }

        [Fact]
        public async Task UpdateAsync_CancelledBooking_AllowsInactiveRoom()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            data.Room.IsActive = false;
            await context.SaveChangesAsync();

            var existing = await AddBookingAsync(
                context,
                data.Guest.Id,
                data.Room.Id);

            var updated = CreateBooking(data.Guest.Id, data.Room.Id);
            updated.Id = existing.Id;
            updated.Status = BookingStatus.Cancelled;

            var result = await service.UpdateAsync(existing.Id, updated);

            Assert.True(result.Success);
            Assert.Null(result.Error);
        }

        [Fact]
        public async Task DeleteAsync_ValidId_DeletesBooking()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var booking = await AddBookingAsync(
                context,
                data.Guest.Id,
                data.Room.Id);

            var result = await service.DeleteAsync(booking.Id);

            Assert.True(result);
            Assert.Empty(await context.Bookings.ToListAsync());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task DeleteAsync_InvalidId_ReturnsFalse(int id)
        {
            using var context = TestDbContextFactory.Create();
            var service = new BookingService(context);

            var result = await service.DeleteAsync(id);

            Assert.False(result);
        }

        [Fact]
        public async Task DeleteAsync_NonExistingId_ReturnsFalse()
        {
            using var context = TestDbContextFactory.Create();
            var service = new BookingService(context);

            var result = await service.DeleteAsync(999);

            Assert.False(result);
        }
    }
}