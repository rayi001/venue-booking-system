namespace VenueBookingSystem.Application.Interfaces.Security
{
    /// <summary>
    /// Provides password hashing and verification functionality.
    /// The implementation is responsible for the chosen hashing algorithm.
    /// </summary>
    public interface IPasswordHasher
    {
        /// <summary>
        /// Creates a secure hash representation of a plain text password.
        /// </summary>
        string HashPassword(string password);


        /// <summary>
        /// Verifies a plain text password against an existing hash.
        /// </summary>
        bool VerifyPassword(string password, string hashedPassword);
    }
}