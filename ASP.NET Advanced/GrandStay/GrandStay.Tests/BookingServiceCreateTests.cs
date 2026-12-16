using GrandStay.Models;
using GrandStay.Services;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Tests
{
    public class BookingServiceCreateTests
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
                TotalPrice = 1m,
                Status = BookingStatus.Confirmed
            };
        }

        [Fact]
        public async Task CreateAsync_ValidBooking_CreatesBookingSuccessfully()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var booking = CreateBooking(data.Guest.Id, data.Room.Id);

            var result = await service.CreateAsync(booking);

            Assert.True(result.Success);
            Assert.Null(result.Error);
            Assert.Equal(BookingStatus.Pending, booking.Status);
            Assert.Equal(300m, booking.TotalPrice);
            Assert.True(booking.CreatedAt > DateTime.MinValue);

            var savedBooking = await context.Bookings.SingleAsync();

            Assert.Equal(data.Guest.Id, savedBooking.GuestId);
            Assert.Equal(data.Room.Id, savedBooking.RoomId);
            Assert.Equal(300m, savedBooking.TotalPrice);
        }

        [Fact]
        public async Task CreateAsync_NullBooking_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var service = new BookingService(context);

            var result = await service.CreateAsync(null!);

            Assert.False(result.Success);
            Assert.Equal("Invalid booking data.", result.Error);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(3, 3)]
        [InlineData(5, 3)]
        public async Task CreateAsync_InvalidDates_ReturnsFailure(
            int checkInOffset,
            int checkOutOffset)
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var booking = CreateBooking(
                data.Guest.Id,
                data.Room.Id,
                CheckIn.AddDays(checkInOffset),
                CheckIn.AddDays(checkOutOffset));

            var result = await service.CreateAsync(booking);

            Assert.False(result.Success);
            Assert.Equal(
                "Check-out date must be after check-in date.",
                result.Error);
        }

        [Fact]
        public async Task CreateAsync_InvalidGuestId_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var booking = CreateBooking(0, data.Room.Id);

            var result = await service.CreateAsync(booking);

            Assert.False(result.Success);
            Assert.Equal("Please select a valid guest.", result.Error);
        }

        [Fact]
        public async Task CreateAsync_InvalidRoomId_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var booking = CreateBooking(data.Guest.Id, 0);

            var result = await service.CreateAsync(booking);

            Assert.False(result.Success);
            Assert.Equal("Please select a valid room.", result.Error);
        }

        [Fact]
        public async Task CreateAsync_NonExistingGuest_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var booking = CreateBooking(999, data.Room.Id);

            var result = await service.CreateAsync(booking);

            Assert.False(result.Success);
            Assert.Equal(
                "The selected guest does not exist.",
                result.Error);
        }

        [Fact]
        public async Task CreateAsync_NonExistingRoom_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            var booking = CreateBooking(data.Guest.Id, 999);

            var result = await service.CreateAsync(booking);

            Assert.False(result.Success);
            Assert.Equal(
                "The selected room does not exist.",
                result.Error);
        }

        [Fact]
        public async Task CreateAsync_InactiveRoom_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            data.Room.IsActive = false;
            await context.SaveChangesAsync();

            var booking = CreateBooking(data.Guest.Id, data.Room.Id);

            var result = await service.CreateAsync(booking);

            Assert.False(result.Success);
            Assert.Equal(
                "The selected room is not active.",
                result.Error);
        }

        [Fact]
        public async Task CreateAsync_OverlappingBooking_ReturnsFailure()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            context.Bookings.Add(new Booking
            {
                GuestId = data.Guest.Id,
                RoomId = data.Room.Id,
                CheckIn = CheckIn,
                CheckOut = CheckIn.AddDays(3),
                TotalPrice = 300m,
                Status = BookingStatus.Confirmed,
                CreatedAt = DateTime.UtcNow
            });

            await context.SaveChangesAsync();

            var newBooking = CreateBooking(
                data.SecondGuest.Id,
                data.Room.Id,
                CheckIn.AddDays(1),
                CheckIn.AddDays(4));

            var result = await service.CreateAsync(newBooking);

            Assert.False(result.Success);
            Assert.Equal(
                "The selected room is already booked for these dates.",
                result.Error);

            Assert.Single(await context.Bookings.ToListAsync());
        }

        [Fact]
        public async Task CreateAsync_CancelledExistingBooking_AllowsNewBooking()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);
            var service = new BookingService(context);

            context.Bookings.Add(new Booking
            {
                GuestId = data.Guest.Id,
                RoomId = data.Room.Id,
                CheckIn = CheckIn,
                CheckOut = CheckIn.AddDays(3),
                TotalPrice = 300m,
                Status = BookingStatus.Cancelled,
                CreatedAt = DateTime.UtcNow
            });

            await context.SaveChangesAsync();

            var newBooking = CreateBooking(
                data.SecondGuest.Id,
                data.Room.Id);

            var result = await service.CreateAsync(newBooking);

            Assert.True(result.Success);
            Assert.Equal(BookingStatus.Pending, newBooking.Status);
            Assert.Equal(2, await context.Bookings.CountAsync());
        }
    }
}