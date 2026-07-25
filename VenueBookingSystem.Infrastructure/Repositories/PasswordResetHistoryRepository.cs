using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Infrastructure.Repositories
{
    public class PasswordResetHistoryRepository
        : IPasswordResetHistoryRepository
    {
        private readonly ApplicationDbContext _context;


        public PasswordResetHistoryRepository(
            ApplicationDbContext context)
        {
            _context = context;
        }


        public async Task AddAsync(
            PasswordResetHistory history)
        {
            await _context.PasswordResetHistories
                .AddAsync(history);

            await _context.SaveChangesAsync();
        }
    }
}