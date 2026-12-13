using GrandStay.Models;
using Microsoft.EntityFrameworkCore;

namespace GrandStay.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(
            IServiceProvider serviceProvider)
        {
            var context = serviceProvider
                .GetRequiredService<ApplicationDbContext>();

            await using var transaction =
                await context.Database.BeginTransactionAsync();

            var roomTypes = new[]
            {
                new RoomType
                {
                    Name = "Single",
                    Description = "Comfortable room for one guest.",
                    BasePrice = 60,
                    MaxOccupancy = 1
                },
                new RoomType
                {
                    Name = "Double",
                    Description = "Comfortable room for two guests.",
                    BasePrice = 85,
                    MaxOccupancy = 2
                },
                new RoomType
                {
                    Name = "Deluxe",
                    Description = "Spacious room with additional comfort.",
                    BasePrice = 120,
                    MaxOccupancy = 3
                },
                new RoomType
                {
                    Name = "Suite",
                    Description = "Premium suite with a separate living area.",
                    BasePrice = 180,
                    MaxOccupancy = 4
                }
            };

            foreach (var roomType in roomTypes)
            {
                bool exists = await context.RoomTypes
                    .AnyAsync(rt => rt.Name == roomType.Name);

                if (!exists)
                {
                    context.RoomTypes.Add(roomType);
                }
            }

            await context.SaveChangesAsync();

            var single = await context.RoomTypes
                .FirstAsync(rt => rt.Name == "Single");

            var doubleRoom = await context.RoomTypes
                .FirstAsync(rt => rt.Name == "Double");

            var deluxe = await context.RoomTypes
                .FirstAsync(rt => rt.Name == "Deluxe");

            var suite = await context.RoomTypes
                .FirstAsync(rt => rt.Name == "Suite");

            var rooms = new[]
            {
                new Room
                {
                    RoomNumber = "101",
                    Description = "Single room on the first floor.",
                    RoomTypeId = single.Id,
                    IsActive = true
                },
                new Room
                {
                    RoomNumber = "102",
                    Description = "Single room with a quiet view.",
                    RoomTypeId = single.Id,
                    IsActive = true
                },
                new Room
                {
                    RoomNumber = "201",
                    Description = "Double room on the second floor.",
                    RoomTypeId = doubleRoom.Id,
                    IsActive = true
                },
                new Room
                {
                    RoomNumber = "202",
                    Description = "Double room with a balcony.",
                    RoomTypeId = doubleRoom.Id,
                    IsActive = true
                },
                new Room
                {
                    RoomNumber = "203",
                    Description = "Double room with a city view.",
                    RoomTypeId = doubleRoom.Id,
                    IsActive = true
                },
                new Room
                {
                    RoomNumber = "301",
                    Description = "Deluxe room with additional space.",
                    RoomTypeId = deluxe.Id,
                    IsActive = true
                },
                new Room
                {
                    RoomNumber = "302",
                    Description = "Deluxe room with a balcony.",
                    RoomTypeId = deluxe.Id,
                    IsActive = true
                },
                new Room
                {
                    RoomNumber = "401",
                    Description = "Premium suite with a living area.",
                    RoomTypeId = suite.Id,
                    IsActive = true
                }
            };

            foreach (var room in rooms)
            {
                bool exists = await context.Rooms
                    .AnyAsync(r => r.RoomNumber == room.RoomNumber);

                if (!exists)
                {
                    context.Rooms.Add(room);
                }
            }

            await context.SaveChangesAsync();

            var amenities = new[]
            {
                new Amenity
                {
                    Name = "Wi-Fi",
                    Description = "Free wireless internet access."
                },
                new Amenity
                {
                    Name = "Air Conditioning",
                    Description = "Air conditioning in the room."
                },
                new Amenity
                {
                    Name = "Television",
                    Description = "Flat-screen television."
                },
                new Amenity
                {
                    Name = "Mini Bar",
                    Description = "Mini bar available in the room."
                },
                new Amenity
                {
                    Name = "Balcony",
                    Description = "Private balcony."
                },
                new Amenity
                {
                    Name = "Parking",
                    Description = "Access to hotel parking."
                },
                new Amenity
                {
                    Name = "Room Service",
                    Description = "Room service available."
                }
            };

            foreach (var amenity in amenities)
            {
                bool exists = await context.Amenities
                    .AnyAsync(a => a.Name == amenity.Name);

                if (!exists)
                {
                    context.Amenities.Add(amenity);
                }
            }

            await context.SaveChangesAsync();

            var allRooms = await context.Rooms.ToListAsync();
            var allAmenities = await context.Amenities.ToListAsync();

            var wifi = allAmenities.First(a => a.Name == "Wi-Fi");
            var airConditioning = allAmenities
                .First(a => a.Name == "Air Conditioning");
            var television = allAmenities
                .First(a => a.Name == "Television");
            var miniBar = allAmenities.First(a => a.Name == "Mini Bar");
            var balcony = allAmenities.First(a => a.Name == "Balcony");
            var parking = allAmenities.First(a => a.Name == "Parking");
            var roomService = allAmenities
                .First(a => a.Name == "Room Service");

            foreach (var room in allRooms)
            {
                var roomAmenities = new List<Amenity>
                {
                    wifi,
                    airConditioning,
                    television,
                    parking
                };

                if (room.RoomNumber == "202" ||
                    room.RoomNumber == "302" ||
                    room.RoomNumber == "401")
                {
                    roomAmenities.Add(balcony);
                }

                if (room.RoomNumber == "301" ||
                    room.RoomNumber == "302" ||
                    room.RoomNumber == "401")
                {
                    roomAmenities.Add(miniBar);
                    roomAmenities.Add(roomService);
                }

                foreach (var amenity in roomAmenities)
                {
                    bool exists = await context.RoomAmenities
                        .AnyAsync(ra =>
                            ra.RoomId == room.Id &&
                            ra.AmenityId == amenity.Id);

                    if (!exists)
                    {
                        context.RoomAmenities.Add(new RoomAmenity
                        {
                            RoomId = room.Id,
                            AmenityId = amenity.Id
                        });
                    }
                }
            }

            await context.SaveChangesAsync();

            var guests = new[]
            {
                new Guest
                {
                    FirstName = "John",
                    LastName = "Smith",
                    Email = "john.smith@example.com",
                    PhoneNumber = "+359888111111"
                },
                new Guest
                {
                    FirstName = "Emma",
                    LastName = "Johnson",
                    Email = "emma.johnson@example.com",
                    PhoneNumber = "+359888222222"
                },
                new Guest
                {
                    FirstName = "Michael",
                    LastName = "Brown",
                    Email = "michael.brown@example.com",
                    PhoneNumber = "+359888333333"
                },
                new Guest
                {
                    FirstName = "Sophia",
                    LastName = "Davis",
                    Email = "sophia.davis@example.com",
                    PhoneNumber = "+359888444444"
                },
                new Guest
                {
                    FirstName = "Daniel",
                    LastName = "Wilson",
                    Email = "daniel.wilson@example.com",
                    PhoneNumber = "+359888555555"
                },
                new Guest
                {
                    FirstName = "Olivia",
                    LastName = "Taylor",
                    Email = "olivia.taylor@example.com",
                    PhoneNumber = "+359888666666"
                }
            };

            foreach (var guest in guests)
            {
                bool exists = await context.Guests
                    .AnyAsync(g => g.Email == guest.Email);

                if (!exists)
                {
                    context.Guests.Add(guest);
                }
            }

            await context.SaveChangesAsync();

            await transaction.CommitAsync();
        }
    }
}