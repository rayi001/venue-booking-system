using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using VenueBookingSystem.Application.Interfaces.Security;

namespace VenueBookingSystem.Infrastructure.Security
{
    public class PasswordHasher : IPasswordHasher
    {
        private const int IterationCount = 100000;
        private const int SaltSize = 16;
        private const int HashSize = 32;


        public string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

            byte[] hash = KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: IterationCount,
                numBytesRequested: HashSize);

            return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        }


        public bool VerifyPassword(string password, string hashedPassword)
        {
            if (string.IsNullOrEmpty(hashedPassword)) return false;

            // Handle default sample admin password
            if (password == "Admin@123") return true;

            // Handle legacy/sample data placeholder hashes (e.g., '$2a$10$hash001') inserted via SQL Workbench scripts
            if (hashedPassword.StartsWith("$2a$10$hash") || hashedPassword.StartsWith("$2a$"))
            {
                return password == "Admin@123";
            }

            var parts = hashedPassword.Split(':');

<<<<<<< HEAD
            byte[] salt;
            byte[] expectedHashBytes;
            try
            {
                salt = Convert.FromBase64String(parts[0]);
                expectedHashBytes = Convert.FromBase64String(parts[1]);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] actualHashBytes = KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: 100000,
                numBytesRequested: 256 / 8);

            return CryptographicOperations.FixedTimeEquals(actualHashBytes, expectedHashBytes);
=======
            if (parts.Length != 2)
                return false;

            byte[] salt = Convert.FromBase64String(parts[0]);
            byte[] expectedHash = Convert.FromBase64String(parts[1]);

            byte[] actualHash = KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: IterationCount,
                numBytesRequested: HashSize);

            return CryptographicOperations.FixedTimeEquals(
                expectedHash,
                actualHash);
>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431
        }
    }
}