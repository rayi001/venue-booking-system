using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Common.Settings;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Application.Security;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IRoleRepository _roleRepository;
        private readonly IEmailVerificationService _emailVerificationService;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IRefreshTokenService _refreshTokenService;
        private readonly EmailSettings _emailSettings;

        public AuthService(
            IUserRepository userRepository,
            IPasswordHasher passwordHasher,
            IRoleRepository roleRepository,
            IEmailVerificationService emailVerificationService,
            IJwtTokenService jwtTokenService,
            IRefreshTokenService refreshTokenService,
            IOptions<EmailSettings>? emailSettings = null)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
            _roleRepository = roleRepository;
            _emailVerificationService = emailVerificationService;
            _jwtTokenService = jwtTokenService;
            _refreshTokenService = refreshTokenService;
            _emailSettings = emailSettings?.Value ?? new EmailSettings();
        }




        public async Task<User> RegisterAsync(
            string email,
            string password,
            string firstName,
            string lastName,
            string? role = null)
        {
            email = email.Trim().ToLower();


            if (string.IsNullOrWhiteSpace(email))
                throw new Exception("Email is required.");


            if (string.IsNullOrWhiteSpace(firstName))
                throw new Exception("First name is required.");


            if (string.IsNullOrWhiteSpace(lastName))
                throw new Exception("Last name is required.");


            if (password.Length < 8)
                throw new Exception(
                    "Password must be at least 8 characters.");



            var existingUser =
                await _userRepository.GetByEmailAsync(email);


            if (existingUser != null)
                throw new InvalidOperationException("An account with this email already exists.");

            var defaultRole = await _roleRepository.GetByNameAsync(RolePermissionMap.RoleNames.Lecturer)
                ?? throw new InvalidOperationException($"Default role '{RolePermissionMap.RoleNames.Lecturer}' was not found.");

            var user = new User
            {
                Id = Guid.NewGuid(),

                Email = email,

                PasswordHash =
                    _passwordHasher.HashPassword(password),

                FirstName = firstName.Trim(),

                LastName = lastName.Trim(),

                RoleId = defaultRole.Id,
                Role = defaultRole,
                IsEmailVerified = false,
                VerifiedAt = null,

                MustChangePassword = false,

                PasswordChangedAt = DateTime.UtcNow,

                IsActive = true,

                FailedLoginAttempts = 0,

                CreatedAt = DateTime.UtcNow
            };



            await _userRepository.AddAsync(user);



            await _emailVerificationService
                .CreateVerificationTokenAsync(user);



            var createdUser =
                await _userRepository.GetByIdAsync(user.Id);


            return createdUser!;
        }





        public async Task<AuthenticationResult> LoginAsync(
            string email,
            string password)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new UnauthorizedAccessException("Invalid email or password.");


            email = email.Trim().ToLower();


            var user =
                await _userRepository.GetByEmailAsync(email);



            if (user == null)
                throw new UnauthorizedAccessException(
                    "Invalid email or password.");



            if (!user.IsActive)
                throw new Exception(
                    "This account has been disabled.");

            if (!user.IsEmailVerified)
            {
                throw new Exception("Please verify your email address before signing in.");
            }



            if (user.LockoutEnd.HasValue &&
                user.LockoutEnd.Value > DateTime.UtcNow)
            {
                throw new Exception(
                    "Your account is temporarily locked. Please try again later.");
            }



            var validPassword =
                _passwordHasher.VerifyPassword(
                    password,
                    user.PasswordHash);



            if (!validPassword)
            {
                user.FailedLoginAttempts++;


                if (user.FailedLoginAttempts >= 5)
                {
                    user.LockoutEnd =
                        DateTime.UtcNow.AddMinutes(15);
                }

                user.UpdatedAt =
                    DateTime.UtcNow;
                await _userRepository.UpdateAsync(user);
                throw new UnauthorizedAccessException(
                    "Invalid email or password.");
            }



            user.FailedLoginAttempts = 0;

            user.LockoutEnd = null;

            var sessionStartedAt = NormalizeUtcTimestamp(DateTime.UtcNow);

            user.LastLoginAt = sessionStartedAt;

            user.UpdatedAt = DateTime.UtcNow;



            await _userRepository.UpdateAsync(user);

            await _refreshTokenService
                .RevokeAllUserTokensAsync(user.Id);



            var authenticatedUser =
                await _userRepository.GetByIdAsync(user.Id);


            if (authenticatedUser == null)
                throw new Exception(
                    "Unable to load authenticated user.");
            var authenticationResult =
                _jwtTokenService
                    .GenerateToken(
                        authenticatedUser,
                        sessionStartedAt);

            var refreshToken =
                await _refreshTokenService
                    .CreateRefreshTokenAsync(
                        authenticatedUser,
                        null);

            authenticationResult.RefreshToken =
                refreshToken.Token;

            return authenticationResult;
        }

        public async Task<AuthenticationResult> SsoLoginAsync(
            string provider,
            string email,
            string? firstName = null,
            string? lastName = null,
            string? idToken = null)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new Exception("Enterprise SSO email address is required.");

            email = email.Trim().ToLower();
            var user = await _userRepository.GetByEmailAsync(email);

            if (user == null)
            {
                var givenName = !string.IsNullOrWhiteSpace(firstName) ? firstName.Trim() : email.Split('@')[0];
                var surName = !string.IsNullOrWhiteSpace(lastName) ? lastName.Trim() : "User";
                var defaultRole = await _roleRepository.GetByNameAsync(RolePermissionMap.RoleNames.Lecturer)
                    ?? throw new InvalidOperationException($"Default role '{RolePermissionMap.RoleNames.Lecturer}' was not found.");

                user = new User
                {
                    Id = Guid.NewGuid(),
                    Email = email,
                    FirstName = givenName,
                    LastName = surName,
                    PasswordHash = _passwordHasher.HashPassword(Guid.NewGuid().ToString("N")),
                    RoleId = defaultRole.Id,
                    Role = defaultRole,
                    IsEmailVerified = false,
                    VerifiedAt = null,
                    MustChangePassword = false,
                    PasswordChangedAt = DateTime.UtcNow,
                    IsActive = true,
                    FailedLoginAttempts = 0,
                    CreatedAt = DateTime.UtcNow
                };

                await _userRepository.AddAsync(user);
                await _emailVerificationService.CreateVerificationTokenAsync(user);
                throw new InvalidOperationException("Please verify your email address before signing in. A verification email has been sent.");
            }

            if (!user.IsActive)
                throw new Exception("This enterprise account has been disabled.");

            if (!user.IsEmailVerified)
            {
                await _emailVerificationService.CreateVerificationTokenAsync(user);
                throw new InvalidOperationException("Please verify your email address before signing in. A new verification email has been sent.");
            }

            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;
            var sessionStartedAt = NormalizeUtcTimestamp(DateTime.UtcNow);
            user.LastLoginAt = sessionStartedAt;
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(user);
            await _refreshTokenService.RevokeAllUserTokensAsync(user.Id);

            var authenticatedUser = await _userRepository.GetByIdAsync(user.Id)
                ?? throw new Exception("Unable to load authenticated enterprise user.");
            var authenticationResult = _jwtTokenService.GenerateToken(authenticatedUser, sessionStartedAt);
            var refreshToken = await _refreshTokenService.CreateRefreshTokenAsync(authenticatedUser, null);
            authenticationResult.RefreshToken = refreshToken.Token;
            return authenticationResult;
        }






        public async Task<AuthenticationResult> RefreshTokenAsync(
            string refreshToken,
            string? ipAddress)
        {
            var existingToken =
                await _refreshTokenService
                    .GetRefreshTokenAsync(refreshToken);



            if (existingToken == null)
            {
                throw new Exception(
                    "Invalid refresh token.");
            }



            if (!existingToken.IsActive)
            {
                await _refreshTokenService
                    .RevokeAllUserTokensAsync(
                        existingToken.UserId);


                throw new Exception(
                    "Refresh token reuse detected. All sessions have been revoked.");
            }



            var user =
                await _userRepository
                    .GetByIdAsync(existingToken.UserId);



            if (user == null)
            {
                throw new Exception(
                    "User associated with refresh token no longer exists.");
            }



            await _refreshTokenService
                .RevokeRefreshTokenAsync(existingToken);




            var authenticationResult =
                _jwtTokenService
                    .GenerateToken(user);




            var newRefreshToken =
                await _refreshTokenService
                    .CreateRefreshTokenAsync(
                        user,
                        ipAddress);




            authenticationResult.RefreshToken =
                newRefreshToken.Token;



            return authenticationResult;
        }






        public async Task LogoutAsync(
            string refreshToken)
        {
            var storedToken =
                await _refreshTokenService
                    .GetRefreshTokenAsync(refreshToken);



            if (storedToken == null)
            {
                return;
            }



            await _refreshTokenService
                .RevokeRefreshTokenAsync(
                    storedToken);
        }

        public async Task<User> GetCurrentUserAsync(
    Guid userId)
        {
            var user =
                await _userRepository.GetByIdAsync(userId);


            if (user == null)
            {
                throw new Exception(
                    "User not found.");
            }


            if (!user.IsActive)
            {
                throw new Exception(
                    "This account has been disabled.");
            }


            if (user.Role == null)
            {
                throw new Exception(
                    "User role information could not be loaded.");
            }

            return user;
        }

        public async Task ChangePasswordAsync(
            Guid userId,
            string currentPassword,
            string newPassword)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
                throw new Exception("User account not found.");

            if (!user.IsActive)
                throw new Exception("This account has been disabled.");

            var validPassword = _passwordHasher.VerifyPassword(currentPassword, user.PasswordHash);
            if (!validPassword)
                throw new Exception("Current password entered is incorrect.");

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                throw new Exception("New password must be at least 6 characters long.");

            user.PasswordHash = _passwordHasher.HashPassword(newPassword);
            user.PasswordChangedAt = DateTime.UtcNow;
            user.MustChangePassword = false;

            await _userRepository.UpdateAsync(user);
        }

        private static DateTime NormalizeUtcTimestamp(DateTime timestamp)
        {
            var utc = timestamp.Kind == DateTimeKind.Utc
                ? timestamp
                : timestamp.ToUniversalTime();

            var normalizedTicks = utc.Ticks - (utc.Ticks % 10);
            return new DateTime(normalizedTicks, DateTimeKind.Utc);
        }
    }
}
