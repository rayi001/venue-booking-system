using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Seed
{
    public static class RoleSeeder
    {
        public static async Task SeedAsync(
            ApplicationDbContext context)
        {
            if (await context.Roles.AnyAsync())
            {
                return;
            }


            var roles = new List<Role>
            {
                new Role
                {
                    Id = 1,
                    Name = "Administrator",
                    Description = "System administrator"
                },

                new Role
                {
                    Id = 2,
                    Name = "Student",
                    Description = "Student who can request venue bookings"
                },

                new Role
                {
                    Id = 3,
                    Name = "Lecturer",
                    Description = "Lecturer who can request academic venue bookings"
                }
            };


            await context.Roles.AddRangeAsync(roles);

            await context.SaveChangesAsync();
        }
    }
}