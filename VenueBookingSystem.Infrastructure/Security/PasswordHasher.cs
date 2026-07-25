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
            var parts = hashedPassword.Split(':');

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
        }
    }
}