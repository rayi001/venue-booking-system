using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Application.Security;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Common.Settings;

namespace VenueBookingSystem.Infrastructure.Security
{
    public class JwtTokenService : IJwtTokenService
    {
        public const string SessionTimeClaim = "session_time_ticks";

        private readonly JwtSettings _settings;

        public JwtTokenService(
            IOptions<JwtSettings> settings)
        {
            _settings = settings.Value;
        }

        public AuthenticationResult GenerateToken(
            User user,
            DateTime? issuedAt = null)
        {
            if (user.Role == null)
            {
                throw new Exception(
                    "User role must be loaded before generating JWT.");
            }

            var sessionTime = NormalizeUtcTimestamp(
                issuedAt ?? DateTime.UtcNow);

            var expiresAt =
                sessionTime.AddMinutes(
                    _settings.ExpiryMinutes);

            var claims = new[]
            {
                new Claim(
                    JwtRegisteredClaimNames.Sub,
                    user.Id.ToString()),

                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.Id.ToString()),

                new Claim(
                    JwtRegisteredClaimNames.Email,
                    user.Email),

                new Claim(
                    ClaimTypes.Name,
                    $"{user.FirstName} {user.LastName}"),

                new Claim(
                    ClaimTypes.Role,
                    user.Role.Name),

                new Claim(
                    SessionTimeClaim,
                    sessionTime.Ticks.ToString())
            }
            .Concat(
                RolePermissionMap
                    .GetPermissionsForRole(user.Role.Name)
                    .Select(permission => new Claim(AppPermissions.ClaimType, permission)))
            .ToArray();

            var key =
                new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(
                        _settings.SecretKey));

            var credentials =
                new SigningCredentials(
                    key,
                    SecurityAlgorithms.HmacSha256);

            var token =
                new JwtSecurityToken(
                    issuer: _settings.Issuer,
                    audience: _settings.Audience,
                    claims: claims,
                    expires: expiresAt,
                    signingCredentials: credentials);

            var accessToken =
                new JwtSecurityTokenHandler()
                    .WriteToken(token);

            return new AuthenticationResult
            {
                AccessToken = accessToken,

                ExpiresAt = expiresAt,

                UserId = user.Id,

                Email = user.Email,

                FirstName = user.FirstName,

                LastName = user.LastName,

                Role = user.Role.Name,

                Permissions = RolePermissionMap
                    .GetPermissionsForRole(user.Role.Name)
                    .ToList()
            };
        }

        public string GenerateRefreshToken()
        {
            var randomBytes = RandomNumberGenerator.GetBytes(64);

            return Convert.ToBase64String(randomBytes);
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
