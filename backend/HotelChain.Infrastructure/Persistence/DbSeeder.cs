using HotelChain.Domain.Entities;
using HotelChain.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelChain.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (!await context.Users.AnyAsync())
        {
            context.Users.Add(new User
            {
                Username = "admin",
                Email = "admin@hotelchain.gr",
                FullName = "System Administrator",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                Role = UserRole.Admin
            });
            await context.SaveChangesAsync();
        }

        if (!await context.RoomTypes.AnyAsync())
        {
            var single = new RoomType { Name = "Single", Description = "Cozy single room with city view", MaxGuests = 1, BasePricePerNight = 75.00m };
            var doubleRoom = new RoomType { Name = "Double", Description = "Spacious double room with queen bed", MaxGuests = 2, BasePricePerNight = 120.00m };
            var suite = new RoomType { Name = "Executive Suite", Description = "Luxury suite with living area and balcony", MaxGuests = 4, BasePricePerNight = 240.00m };

            context.RoomTypes.AddRange(single, doubleRoom, suite);
            await context.SaveChangesAsync();

            var athens = new Hotel
            {
                Name = "Acropolis Grand Hotel",
                City = "Athens",
                Address = "14 Dionysiou Areopagitou",
                StarRating = 5,
                Phone = "+30 210 5550101",
                Rooms = new List<Room>
                {
                    new() { RoomNumber = "101", Floor = 1, RoomTypeId = single.Id },
                    new() { RoomNumber = "201", Floor = 2, RoomTypeId = doubleRoom.Id },
                    new() { RoomNumber = "301", Floor = 3, RoomTypeId = suite.Id }
                }
            };

            var thessaloniki = new Hotel
            {
                Name = "Thermaikos Bay Hotel",
                City = "Thessaloniki",
                Address = "28 Nikis Avenue",
                StarRating = 4,
                Phone = "+30 2310 5550202",
                Rooms = new List<Room>
                {
                    new() { RoomNumber = "102", Floor = 1, RoomTypeId = doubleRoom.Id },
                    new() { RoomNumber = "202", Floor = 2, RoomTypeId = suite.Id }
                }
            };

            context.Hotels.AddRange(athens, thessaloniki);
            await context.SaveChangesAsync();
        }
    }
}
