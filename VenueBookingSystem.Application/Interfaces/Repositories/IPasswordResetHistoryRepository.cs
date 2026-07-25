using System.Threading.Tasks;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces.Repositories
{
    public interface IPasswordResetHistoryRepository
    {
        Task AddAsync(
            PasswordResetHistory history);
    }
}