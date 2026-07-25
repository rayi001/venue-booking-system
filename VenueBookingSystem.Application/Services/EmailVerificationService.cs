using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Interfaces.Email;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Services
{
    public class EmailVerificationService : IEmailVerificationService
    {
        private readonly IEmailVerificationTokenRepository _tokenRepository;
        private readonly IUserRepository _userRepository;
        private readonly IEmailService _emailService;


        public EmailVerificationService(
            IEmailVerificationTokenRepository tokenRepository,
            IUserRepository userRepository,
            IEmailService emailService)
        {
            _tokenRepository = tokenRepository;
            _userRepository = userRepository;
            _emailService = emailService;
        }


        public async Task CreateVerificationTokenAsync(User user)
        {
            var existingToken =
                await _tokenRepository.GetActiveTokenAsync(user.Id);


            if (existingToken != null)
            {
                existingToken.UsedAt = DateTime.UtcNow;

                await _tokenRepository.UpdateAsync(existingToken);
            }


            var token = GenerateSecureToken();


            var verificationToken = new EmailVerificationToken
            {
                Id = Guid.NewGuid(),

                UserId = user.Id,

                Token = token,

                ExpiresAt = DateTime.UtcNow.AddHours(24),

                CreatedAt = DateTime.UtcNow
            };


            await _tokenRepository.AddAsync(verificationToken);


            await _emailService.SendEmailVerificationAsync(
                user.Email,
                user.FirstName,
                token);
        }


        public async Task<bool> VerifyEmailAsync(string token)
        {
            var verificationToken =
                await _tokenRepository.GetByTokenAsync(token);


            if (verificationToken == null)
            {
                return false;
            }


            if (verificationToken.UsedAt.HasValue)
            {
                return false;
            }


            if (verificationToken.ExpiresAt < DateTime.UtcNow)
            {
                return false;
            }


            var user = verificationToken.User;


            user.IsEmailVerified = true;

            user.VerifiedAt = DateTime.UtcNow;


            verificationToken.UsedAt = DateTime.UtcNow;


            await _userRepository.UpdateAsync(user);

            await _tokenRepository.UpdateAsync(verificationToken);


            return true;
        }


        public async Task ResendVerificationEmailAsync(User user)
        {
            await CreateVerificationTokenAsync(user);
        }


        private static string GenerateSecureToken()
        {
            byte[] bytes = RandomNumberGenerator.GetBytes(64);

            return Convert.ToBase64String(bytes)
                .Replace("+", "-")
                .Replace("/", "_")
                .Replace("=", "");
        }
    }
}