using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Common.Settings;
using VenueBookingSystem.Infrastructure.Security;
using Xunit;

namespace VenueBookingSystem.Tests;

public class JwtTokenServiceTests
{
    private readonly JwtSettings _settings =
        new()
        {
            SecretKey =
                "VenueBookingSystem_Development_Key_2026_Secure_123456",

            Issuer =
                "VenueBookingSystem.Api",

            Audience =
                "VenueBookingSystem.Client",

            ExpiryMinutes = 60
        };


    [Fact]
    public void GenerateToken_ValidUser_ReturnsJwtToken()
    {
        var service =
            CreateService();


        var user =
            CreateUser();


        var result =
            service.GenerateToken(user);


        Assert.NotNull(result);

        Assert.False(
            string.IsNullOrWhiteSpace(
                result.AccessToken));


        Assert.Equal(
            user.Id,
            result.UserId);


        Assert.Equal(
            user.Email,
            result.Email);


        Assert.Equal(
            "Student",
            result.Role);
    }



    [Fact]
    public void GenerateToken_TokenContainsUserClaims()
    {
        var service =
            CreateService();


        var user =
            CreateUser();


        var result =
            service.GenerateToken(user);


        var handler =
            new JwtSecurityTokenHandler();


        var token =
            handler.ReadJwtToken(
                result.AccessToken);


        Assert.Equal(
            user.Id.ToString(),
            token.Claims
                .First(x =>
                    x.Type ==
                    ClaimTypes.NameIdentifier)
                .Value);



        Assert.Equal(
            user.Email,
            token.Claims
                .First(x =>
                    x.Type ==
                    JwtRegisteredClaimNames.Email)
                .Value);



        Assert.Equal(
            "Student",
            token.Claims
                .First(x =>
                    x.Type ==
                    ClaimTypes.Role)
                .Value);
    }



    [Fact]
    public void GenerateToken_UserWithoutRole_ThrowsException()
    {
        var service =
            CreateService();


        var user =
            CreateUser();

        user.Role = null!;


        var exception =
            Assert.Throws<Exception>(
                () =>
                    service.GenerateToken(user));


        Assert.Contains(
            "role",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }



    [Fact]
    public void GenerateRefreshToken_ReturnsUniqueValues()
    {
        var service =
            CreateService();


        var token1 =
            service.GenerateRefreshToken();


        var token2 =
            service.GenerateRefreshToken();


        Assert.NotNull(token1);

        Assert.NotNull(token2);


        Assert.NotEqual(
            token1,
            token2);
    }



    private JwtTokenService CreateService()
    {
        return new JwtTokenService(
            Options.Create(_settings));
    }



    private static User CreateUser()
    {
        return new User
        {
            Id =
                Guid.NewGuid(),

            Email =
                "student@test.com",

            FirstName =
                "John",

            LastName =
                "Smith",

            Role =
                new Role
                {
                    Id = 2,

                    Name =
                        "Student",

                    Description =
                        "Student user"
                }
        };
    }
}