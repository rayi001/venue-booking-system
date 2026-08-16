using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;


        public UserService(
            IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }





        public async Task<List<User>> GetAllUsersAsync()
        {
            return await _userRepository.GetAllAsync();
        }





        public async Task<User> GetUserByIdAsync(
            Guid userId)
        {
            var user =
                await _userRepository.GetByIdAsync(
                    userId);


            if (user == null)
            {
                throw new Exception(
                    "User not found.");
            }


            return user;
        }





        public async Task<User> UpdateUserAsync(
            Guid userId,
            string firstName,
            string lastName,
            string email)
        {
            var user =
                await GetUserByIdAsync(
                    userId);


            email =
                email.Trim()
                     .ToLower();


            var existingUser =
                await _userRepository
                    .GetByEmailAsync(email);


            if (existingUser != null &&
                existingUser.Id != user.Id)
            {
                throw new Exception(
                    "Email is already in use.");
            }


            user.FirstName =
                firstName.Trim();


            user.LastName =
                lastName.Trim();


            user.Email =
                email;


            user.UpdatedAt =
                DateTime.UtcNow;


            await _userRepository
                .UpdateAsync(user);


            return user;
        }


        public async Task<User> UpdateProfileAsync(
            Guid userId,
            string firstName,
            string lastName,
            string email,
            string? profileImageUrl)
        {
            var user = await GetUserByIdAsync(userId);
            email = email.Trim().ToLower();

            var existingUser = await _userRepository.GetByEmailAsync(email);
            if (existingUser != null && existingUser.Id != user.Id)
            {
                throw new Exception("Email is already in use by another user.");
            }

            user.FirstName = firstName.Trim();
            user.LastName = lastName.Trim();
            user.Email = email;
            if (!string.IsNullOrWhiteSpace(profileImageUrl))
            {
                user.ProfileImageUrl = profileImageUrl.Trim();
            }
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(user);
            return user;
        }





        public async Task<User> UpdateUserRoleAsync(
            Guid userId,
            int roleId)
        {
            if (roleId < 1 ||
                roleId > 3)
            {
                throw new Exception(
                    "Invalid role.");
            }


            var user =
                await GetUserByIdAsync(
                    userId);


            user.RoleId =
                roleId;


            user.UpdatedAt =
                DateTime.UtcNow;


            await _userRepository
                .UpdateAsync(user);


            return user;
        }





        public async Task<User> UpdateUserStatusAsync(
            Guid userId,
            bool isActive)
        {
            var user =
                await GetUserByIdAsync(
                    userId);


            user.IsActive =
                isActive;


            user.UpdatedAt =
                DateTime.UtcNow;


            await _userRepository
                .UpdateAsync(user);


            return user;
        }





        public async Task DeactivateUserAsync(
            Guid userId)
        {
            var user =
                await GetUserByIdAsync(
                    userId);


            user.IsActive = false;

            user.UpdatedAt =
                DateTime.UtcNow;


            await _userRepository
                .UpdateAsync(user);
        }

        public async Task DeleteUserAsync(
            Guid userId)
        {
            var user =
                await GetUserByIdAsync(
                    userId);

            await _userRepository
                .DeleteAsync(user);
        }

        public async Task<User> VerifyUserEmailAsync(
            Guid userId,
            Guid? adminUserId = null)
        {
            var user = await GetUserByIdAsync(userId);
            user.IsEmailVerified = true;
            user.VerifiedAt = DateTime.UtcNow;
            if (adminUserId.HasValue)
            {
                user.VerifiedBy = adminUserId.Value;
            }
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(user);
            return user;
        }
    }
}