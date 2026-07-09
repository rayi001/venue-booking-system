using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Repositories
{
    public class InMemoryUserRepository : IUserRepository
    {
        private static readonly ConcurrentBag<User> _users = new();

        public Task AddAsync(User user)
        {
            _users.Add(user);
            return Task.CompletedTask;
        }

        public Task<User?> GetByEmailAsync(string email)
        {
            var user = _users.FirstOrDefault(u => u.Email == email);
            return Task.FromResult(user);
        }
    }
}
