using System.Collections.Concurrent;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Repositories
{
    public class InMemoryUserRepository : IUserRepository
    {
        private static readonly ConcurrentDictionary<string, User> _users = new(System.StringComparer.OrdinalIgnoreCase);

        public Task AddAsync(User user)
        {
            _users[user.Email] = user;
            return Task.CompletedTask;
        }

        public Task<User?> GetByEmailAsync(string email)
        {
            _users.TryGetValue(email, out var user);
            return Task.FromResult(user);
        }
    }
}
