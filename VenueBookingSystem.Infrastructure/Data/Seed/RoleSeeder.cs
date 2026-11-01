using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Application.Security;

namespace VenueBookingSystem.Infrastructure.Data.Seed
{
    public static class RoleSeeder
    {
        public static async Task SeedAsync(
            ApplicationDbContext context)
        {
            var desiredRoles = new List<Role>
            {
                new Role
                {
                    Id = 1,
                    Name = RolePermissionMap.RoleNames.Administrator,
                    Description = "System administrator"
                },

                new Role
                {
                    Id = 2,
                    Name = RolePermissionMap.RoleNames.Lecturer,
                    Description = "Lecturer who can request academic venue bookings"
                },

                new Role
                {
                    Id = 3,
                    Name = RolePermissionMap.RoleNames.JuniorAdmin,
                    Description = "Junior administrator who can manage common operational tasks"
                }
            };


            var existingRoleNames = await context.Roles
                .Select(r => r.Name)
                .ToListAsync();

            foreach (var role in desiredRoles)
            {
                if (!existingRoleNames.Contains(role.Name, StringComparer.OrdinalIgnoreCase))
                {
                    await context.Roles.AddAsync(role);
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
