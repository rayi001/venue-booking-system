using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces.Repositories
{
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(
            string email);


        Task<User?> GetByIdAsync(
            Guid id);


        Task<List<User>> GetAllAsync();


        Task AddAsync(
            User user);


        Task UpdateAsync(
            User user);

        Task DeleteAsync(
            User user);
    }
}