using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Interfaces.Email;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Services
{
    public class PasswordResetService : IPasswordResetService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordResetTokenRepository _tokenRepository;
        private readonly IPasswordResetHistoryRepository _historyRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IEmailService _emailService;


        public PasswordResetService(
            IUserRepository userRepository,
            IPasswordResetTokenRepository tokenRepository,
            IPasswordResetHistoryRepository historyRepository,
            IPasswordHasher passwordHasher,
            IEmailService emailService)
        {
            _userRepository = userRepository;
            _tokenRepository = tokenRepository;
            _historyRepository = historyRepository;
            _passwordHasher = passwordHasher;
            _emailService = emailService;
        }



        // =====================================================
        // USER SELF SERVICE RESET
        // =====================================================

        public async Task RequestPasswordResetAsync(
            string email)
        {
            email = email.Trim().ToLower();


            var user =
                await _userRepository.GetByEmailAsync(email);


            // Do not reveal whether email exists
            if (user == null)
            {
                return;
            }


            if (!user.IsActive)
            {
                return;
            }


            var existingToken =
                await _tokenRepository
                    .GetActiveTokenAsync(user.Id);


            if (existingToken != null)
            {
                existingToken.UsedAt = DateTime.UtcNow;

                await _tokenRepository
                    .UpdateAsync(existingToken);
            }


            var token = new PasswordResetToken
            {
                Id = Guid.NewGuid(),

                UserId = user.Id,

                Token = GenerateSecureToken(),

                ExpiresAt = DateTime.UtcNow.AddHours(1),

                CreatedAt = DateTime.UtcNow
            };


            await _tokenRepository
                .AddAsync(token);


            await _emailService
                .SendPasswordResetAsync(
                    user.Email,
                    user.FirstName,
                    token.Token);
        }




        public async Task<bool> ValidateResetTokenAsync(
            string token)
        {
            var resetToken =
                await _tokenRepository
                    .GetByTokenAsync(token.Trim());


            if (resetToken == null)
            {
                return false;
            }


            if (resetToken.UsedAt.HasValue)
            {
                return false;
            }


            if (resetToken.ExpiresAt < DateTime.UtcNow)
            {
                return false;
            }


            return true;
        }




        public async Task ResetPasswordAsync(
            string token,
            string newPassword)
        {
            var resetToken =
                await _tokenRepository
                    .GetByTokenAsync(token.Trim());


            if (resetToken == null)
                throw new Exception("Invalid reset token.");


            if (resetToken.UsedAt.HasValue)
                throw new Exception("Reset token already used.");


            if (resetToken.ExpiresAt < DateTime.UtcNow)
                throw new Exception("Reset token expired.");


            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
                throw new Exception(
                    "Password must be at least 8 characters.");



            var user = resetToken.User;


            user.PasswordHash =
                _passwordHasher.HashPassword(newPassword);


            user.PasswordChangedAt =
                DateTime.UtcNow;


            user.MustChangePassword = false;

            // Reset login security state
            user.FailedLoginAttempts = 0;

            user.LockoutEnd = null;

            user.UpdatedAt =
                DateTime.UtcNow;



            resetToken.UsedAt =
                DateTime.UtcNow;



            var history = new PasswordResetHistory
            {
                Id = Guid.NewGuid(),

                UserId = user.Id,

                ResetBy = null,

                ResetMethod = "SelfService",

                TemporaryPasswordIssued = false,

                MustChangePassword = false,

                ResetAt = DateTime.UtcNow
            };



            await _userRepository.UpdateAsync(user);

            await _tokenRepository.UpdateAsync(resetToken);

            await _historyRepository.AddAsync(history);
        }





        // =====================================================
        // ADMIN RESET
        // =====================================================


        public async Task<string> AdminResetPasswordAsync(
            Guid targetUserId,
            Guid adminUserId,
            string? notes = null)
        {
            var user =
                await _userRepository
                    .GetByIdAsync(targetUserId);


            if (user == null)
                throw new Exception("User not found.");



            var temporaryPassword =
                GenerateTemporaryPassword();



            user.PasswordHash =
                _passwordHasher.HashPassword(
                    temporaryPassword);



            user.MustChangePassword = true;


            user.PasswordChangedAt =
                DateTime.UtcNow;


            user.UpdatedAt =
                DateTime.UtcNow;



            var history = new PasswordResetHistory
            {
                Id = Guid.NewGuid(),

                UserId = user.Id,

                ResetBy = adminUserId,

                ResetMethod = "AdminReset",

                TemporaryPasswordIssued = true,

                MustChangePassword = true,

                ResetAt = DateTime.UtcNow,

                Notes = notes
            };



            await _userRepository.UpdateAsync(user);

            await _historyRepository.AddAsync(history);



            return temporaryPassword;
        }





        private static string GenerateSecureToken()
        {
            var bytes =
                RandomNumberGenerator.GetBytes(64);

            return Convert.ToBase64String(bytes)
                    .Replace("+", "-")
                    .Replace("/", "_")
                    .Replace("=", ""); 
        }



        private static string GenerateTemporaryPassword()
        {
            return
                $"Vbs@{Guid.NewGuid():N}"
                    .Substring(0, 12);
        }
    }
}