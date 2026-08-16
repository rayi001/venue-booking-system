using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface IUserService
    {
        Task<List<User>> GetAllUsersAsync();


        Task<User> GetUserByIdAsync(
            Guid userId);


        Task<User> UpdateUserAsync(
            Guid userId,
            string firstName,
            string lastName,
            string email);


        Task<User> UpdateProfileAsync(
            Guid userId,
            string firstName,
            string lastName,
            string email,
            string? profileImageUrl);


        Task<User> UpdateUserRoleAsync(
            Guid userId,
            int roleId);


        Task<User> UpdateUserStatusAsync(
            Guid userId,
            bool isActive);


        Task DeactivateUserAsync(
            Guid userId);

        Task DeleteUserAsync(
            Guid userId);

        Task<User> VerifyUserEmailAsync(
            Guid userId,
            Guid? adminUserId = null);
    }
}