using GrandStay.Models;
using GrandStay.Services;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Tests
{
    public class BookingServiceQueryTests
    {
        private static readonly DateTime CheckIn =
            new DateTime(2026, 12, 20);

        private static Booking CreateBooking(
            int guestId,
            int roomId,
            DateTime createdAt,
            BookingStatus status = BookingStatus.Pending,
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
                Status = status,
                CreatedAt = createdAt
            };
        }

        private static async Task SeedBookingsAsync(
            GrandStay.Data.ApplicationDbContext context)
        {
            var data = await TestDataFactory.SeedBasicDataAsync(context);

            context.Bookings.AddRange(
                CreateBooking(
                    data.Guest.Id,
                    data.Room.Id,
                    new DateTime(2026, 12, 1),
                    BookingStatus.Pending),

                CreateBooking(
                    data.SecondGuest.Id,
                    data.SecondRoom.Id,
                    new DateTime(2026, 12, 2),
                    BookingStatus.Confirmed),

                CreateBooking(
                    data.Guest.Id,
                    data.SecondRoom.Id,
                    new DateTime(2026, 12, 3),
                    BookingStatus.Cancelled));

            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task GetAllAsync_ReturnsAllBookings()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var result = await service.GetAllAsync();

            Assert.Equal(3, result.Count);
            Assert.All(result, booking =>
            {
                Assert.NotNull(booking.Guest);
                Assert.NotNull(booking.Room);
                Assert.NotNull(booking.Room.RoomType);
            });
        }

        [Fact]
        public async Task GetAllAsync_ReturnsBookingsNewestFirst()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var result = await service.GetAllAsync();

            Assert.Equal(
                new DateTime(2026, 12, 3),
                result[0].CreatedAt);

            Assert.Equal(
                new DateTime(2026, 12, 2),
                result[1].CreatedAt);

            Assert.Equal(
                new DateTime(2026, 12, 1),
                result[2].CreatedAt);
        }

        [Fact]
        public async Task GetByIdAsync_ExistingId_ReturnsBooking()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);
            var expected = await context.Bookings.FirstAsync();

            var result = await service.GetByIdAsync(expected.Id);

            Assert.NotNull(result);
            Assert.Equal(expected.Id, result.Id);
            Assert.NotNull(result.Guest);
            Assert.NotNull(result.Room);
            Assert.NotNull(result.Room.RoomType);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetByIdAsync_InvalidId_ReturnsNull(int id)
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var result = await service.GetByIdAsync(id);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetByIdAsync_NonExistingId_ReturnsNull()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var result = await service.GetByIdAsync(999);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetGuestsForDropdownAsync_ReturnsGuestsAlphabetically()
        {
            using var context = TestDbContextFactory.Create();
            await TestDataFactory.SeedBasicDataAsync(context);

            var service = new BookingService(context);

            var result = await service.GetGuestsForDropdownAsync();

            Assert.Equal(2, result.Count);
            Assert.Equal("Emma", result[0].FirstName);
            Assert.Equal("John", result[1].FirstName);
        }

        [Fact]
        public async Task GetRoomsForDropdownAsync_ReturnsOnlyActiveRooms()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);

            data.SecondRoom.IsActive = false;
            await context.SaveChangesAsync();

            var service = new BookingService(context);

            var result = await service.GetRoomsForDropdownAsync();

            Assert.Single(result);
            Assert.Equal(data.Room.Id, result[0].Id);
        }

        [Fact]
        public async Task GetRoomsForDropdownAsync_IncludesSelectedInactiveRoom()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);

            data.SecondRoom.IsActive = false;
            await context.SaveChangesAsync();

            var service = new BookingService(context);

            var result = await service.GetRoomsForDropdownAsync(
                data.SecondRoom.Id);

            Assert.Equal(2, result.Count);
            Assert.Contains(
                result,
                room => room.Id == data.SecondRoom.Id);
        }

        [Fact]
        public async Task GetAllRoomsForFilterAsync_ReturnsActiveAndInactiveRooms()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);

            data.SecondRoom.IsActive = false;
            await context.SaveChangesAsync();

            var service = new BookingService(context);

            var result = await service.GetAllRoomsForFilterAsync();

            Assert.Equal(2, result.Count);
            Assert.Contains(result, room => room.Id == data.Room.Id);
            Assert.Contains(result, room => room.Id == data.SecondRoom.Id);
        }

        [Fact]
        public async Task GetFilteredAsync_WithoutFilters_ReturnsAllBookings()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                null,
                null,
                null,
                1,
                10);

            Assert.Equal(3, totalCount);
            Assert.Equal(3, bookings.Count);
        }

        [Fact]
        public async Task GetFilteredAsync_SearchesGuestFirstNameOrLastName()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                "John",
                null,
                null,
                1,
                10);

            Assert.Equal(3, totalCount);
            Assert.Equal(3, bookings.Count);

            Assert.Contains(
                bookings,
                booking => booking.Guest.FirstName == "John");

            Assert.Contains(
                bookings,
                booking => booking.Guest.LastName == "Johnson");
        }

        [Fact]
        public async Task GetFilteredAsync_SearchesGuestEmail()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                "emma.johnson@example.com",
                null,
                null,
                1,
                10);

            Assert.Equal(1, totalCount);
            Assert.Single(bookings);
            Assert.Equal("Emma", bookings[0].Guest.FirstName);
        }

        [Fact]
        public async Task GetFilteredAsync_FiltersByStatus()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                null,
                BookingStatus.Confirmed,
                null,
                1,
                10);

            Assert.Equal(1, totalCount);
            Assert.Single(bookings);
            Assert.Equal(BookingStatus.Confirmed, bookings[0].Status);
        }

        [Fact]
        public async Task GetFilteredAsync_FiltersByRoom()
        {
            using var context = TestDbContextFactory.Create();
            var data = await TestDataFactory.SeedBasicDataAsync(context);

            context.Bookings.AddRange(
                CreateBooking(
                    data.Guest.Id,
                    data.Room.Id,
                    new DateTime(2026, 12, 1)),

                CreateBooking(
                    data.SecondGuest.Id,
                    data.SecondRoom.Id,
                    new DateTime(2026, 12, 2)));

            await context.SaveChangesAsync();

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                null,
                null,
                data.Room.Id,
                1,
                10);

            Assert.Equal(1, totalCount);
            Assert.Single(bookings);
            Assert.Equal(data.Room.Id, bookings[0].RoomId);
        }

        [Fact]
        public async Task GetFilteredAsync_CombinesFilters()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                "John",
                BookingStatus.Pending,
                null,
                1,
                10);

            Assert.Equal(1, totalCount);
            Assert.Single(bookings);
            Assert.Equal(BookingStatus.Pending, bookings[0].Status);
            Assert.Equal("John", bookings[0].Guest.FirstName);
        }

        [Fact]
        public async Task GetFilteredAsync_ReturnsCorrectPage()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                null,
                null,
                null,
                2,
                2);

            Assert.Equal(3, totalCount);
            Assert.Single(bookings);
            Assert.Equal(
                new DateTime(2026, 12, 1),
                bookings[0].CreatedAt);
        }

        [Fact]
        public async Task GetFilteredAsync_ClampsPageNumberToValidRange()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                null,
                null,
                null,
                99,
                2);

            Assert.Equal(3, totalCount);
            Assert.Single(bookings);
            Assert.Equal(
                new DateTime(2026, 12, 1),
                bookings[0].CreatedAt);
        }

        [Fact]
        public async Task GetFilteredAsync_ClampsInvalidPageNumber()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                null,
                null,
                null,
                0,
                2);

            Assert.Equal(3, totalCount);
            Assert.Equal(2, bookings.Count);
        }

        [Fact]
        public async Task GetFilteredAsync_ClampsPageSize()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                null,
                null,
                null,
                1,
                0);

            Assert.Equal(3, totalCount);
            Assert.Single(bookings);
        }

        [Fact]
        public async Task GetFilteredAsync_NoMatches_ReturnsEmptyList()
        {
            using var context = TestDbContextFactory.Create();
            await SeedBookingsAsync(context);

            var service = new BookingService(context);

            var (bookings, totalCount) = await service.GetFilteredAsync(
                "Nobody",
                null,
                null,
                1,
                10);

            Assert.Equal(0, totalCount);
            Assert.Empty(bookings);
        }
    }
}