using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Seed
{
    public static class UserSeeder
    {
        public static async Task SeedAsync(
            ApplicationDbContext context,
            IPasswordHasher passwordHasher)
        {
            if (await context.Users.AnyAsync())
            {
                return;
            }

            var passwordHash = passwordHasher.HashPassword("Admin@123");

            var users = new List<User>
            {
                new User
                {
                    Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Email = "admin@university.edu",
                    PasswordHash = passwordHash,
                    FirstName = "Alice",
                    LastName = "Johnson",
                    RoleId = 1, // Administrator
                    IsEmailVerified = true,
                    IsActive = true,
                    FailedLoginAttempts = 0,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    Email = "lecturer1@university.edu",
                    PasswordHash = passwordHash,
                    FirstName = "Sarah",
                    LastName = "Lecturer",
                    RoleId = 2, // Lecturer
                    IsEmailVerified = true,
                    IsActive = true,
                    FailedLoginAttempts = 0,
                    CreatedAt = DateTime.UtcNow
                }
            };

            await context.Users.AddRangeAsync(users);
            await context.SaveChangesAsync();
        }
    }
}
