using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Application.Interfaces.Security
{
    public interface IJwtTokenService
    {
        AuthenticationResult GenerateToken(
            User user,
            DateTime? issuedAt = null);

        string GenerateRefreshToken();
    }
}
