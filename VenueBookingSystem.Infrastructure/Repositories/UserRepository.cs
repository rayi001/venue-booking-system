using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Infrastructure.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly ApplicationDbContext _context;


        public UserRepository(
            ApplicationDbContext context)
        {
            _context = context;
        }



        public async Task<User?> GetByEmailAsync(
            string email)
        {
            email =
                email.Trim()
                     .ToLower();


            return await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(
                    u => u.Email == email);
        }




        public async Task<User?> GetByIdAsync(
            Guid id)
        {
            return await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(
                    u => u.Id == id);
        }





        public async Task<List<User>> GetAllAsync()
        {
            return await _context.Users
                .Include(u => u.Role)
                .OrderBy(u => u.CreatedAt)
                .ToListAsync();
        }





        public async Task AddAsync(
            User user)
        {
            await _context.Users.AddAsync(user);

            await _context.SaveChangesAsync();
        }





        public async Task UpdateAsync(
            User user)
        {
            _context.Users.Update(user);

            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(
            User user)
        {
            _context.Users.Remove(user);

            await _context.SaveChangesAsync();
        }

    }
}