using System.Threading.Tasks;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces.Repositories
{
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email);
        Task AddAsync(User user);
    }
}
