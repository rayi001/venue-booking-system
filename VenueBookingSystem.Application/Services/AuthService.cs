using System;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher _passwordHasher;

        public AuthService(IUserRepository userRepository, IPasswordHasher passwordHasher)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
        }

        public async Task<User> RegisterAsync(string email, string password, string firstName, string lastName)
        {
            if (password.Length < 8)
                throw new Exception("Password must be at least 8 characters.");

            var existingUser = await _userRepository.GetByEmailAsync(email);
            if (existingUser != null)
                throw new Exception("User already exists.");

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                PasswordHash = _passwordHasher.HashPassword(password),
                FirstName = firstName,
                LastName = lastName
            };

            await _userRepository.AddAsync(user);
            return user;
        }

        public async Task<User> LoginAsync(string email, string password)
        {
            var user = await _userRepository.GetByEmailAsync(email);
            if (user == null || !_passwordHasher.VerifyPassword(password, user.PasswordHash))
                throw new Exception("Invalid email or password.");

            return user;
        }
    }
}
