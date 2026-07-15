using System.Threading.Tasks;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface IAuthService
    {
        Task<User> RegisterAsync(string email, string password, string firstName, string lastName);
        Task<User> LoginAsync(string email, string password);
    }
}
