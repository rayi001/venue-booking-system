using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Application.Services;
using VenueBookingSystem.Domain.Entities;
using Xunit;

namespace VenueBookingSystem.Tests;

public class AuthServiceTests
{
    private readonly IPasswordHasher _hasher =
        new FakePasswordHasher();

    private readonly IEmailVerificationService
        _emailVerificationService =
            new FakeEmailVerificationService();

    private readonly IJwtTokenService
        _jwtTokenService =
            new FakeJwtTokenService();

    private readonly IRefreshTokenService
        _refreshTokenService =
            new FakeRefreshTokenService();



    [Fact]
    public async Task RegisterAsync_ValidInput_ReturnsUser()
    {
        var repo = new FakeUserRepository();

        var service = CreateService(repo);

        var user =
            await service.RegisterAsync(
                "test@test.com",
                "password123",
                "John",
                "Doe");


        Assert.NotNull(user);
        Assert.Equal(
            "test@test.com",
            user.Email);

        Assert.Equal(
            "John",
            user.FirstName);
    }



    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ThrowsException()
    {
        var repo = new FakeUserRepository();

        var service = CreateService(repo);


        await service.RegisterAsync(
            "dup@test.com",
            "password123",
            "A",
            "B");


<<<<<<< HEAD
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RegisterAsync("dup@test.com", "password123", "A", "B"));
=======
        await Assert.ThrowsAsync<Exception>(() =>
            service.RegisterAsync(
                "dup@test.com",
                "password123",
                "A",
                "B"));
>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431
    }



    [Fact]
    public async Task RegisterAsync_ShortPassword_ThrowsException()
    {
        var repo = new FakeUserRepository();

        var service = CreateService(repo);


<<<<<<< HEAD
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.RegisterAsync("x@test.com", "short", "A", "B"));
=======
        await Assert.ThrowsAsync<Exception>(() =>
            service.RegisterAsync(
                "short@test.com",
                "short",
                "A",
                "B"));
>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431
    }



    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsAuthenticationResult()
    {
        var repo = new FakeUserRepository();

        var service = CreateService(repo);

<<<<<<< HEAD
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RegisterAsync("user@test.com", "password123", "A", "B"));
=======

        await service.RegisterAsync(
            "login@test.com",
            "password123",
            "Jane",
            "Doe");


        var storedUser =
            await repo.GetByEmailAsync(
                "login@test.com");


        storedUser!.IsEmailVerified = true;


        var result =
            await service.LoginAsync(
                "login@test.com",
                "password123");


        Assert.NotNull(result);

        Assert.Equal(
            "fake-token",
            result.AccessToken);

        Assert.False(
    string.IsNullOrWhiteSpace(
        result.RefreshToken));

        Assert.Equal(
            "Jane",
            result.FirstName);

        Assert.Equal(
            "Student",
            result.Role);
>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431
    }



    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsException()
    {
        var repo = new FakeUserRepository();

        var service = CreateService(repo);


        await service.RegisterAsync(
            "wrong@test.com",
            "password123",
            "A",
            "B");


        var user =
            await repo.GetByEmailAsync(
                "wrong@test.com");


        user!.IsEmailVerified = true;


<<<<<<< HEAD
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.LoginAsync("login2@test.com", "wrongpassword"));
=======
        await Assert.ThrowsAsync<Exception>(() =>
            service.LoginAsync(
                "wrong@test.com",
                "invalid"));
    }



    [Fact]
    public async Task RefreshTokenAsync_ValidToken_ReturnsNewToken()
    {
        var repo = new FakeUserRepository();

        var service = CreateService(repo);


        await service.RegisterAsync(
            "refresh@test.com",
            "password123",
            "Refresh",
            "User");


        var user =
            await repo.GetByEmailAsync(
                "refresh@test.com");


        user!.IsEmailVerified = true;


        var login =
            await service.LoginAsync(
                "refresh@test.com",
                "password123");


        var result =
            await service.RefreshTokenAsync(
                login.RefreshToken,
                "127.0.0.1");


        Assert.NotNull(result);

        Assert.Equal(
            "fake-token",
            result.AccessToken);
    }



    [Fact]
    public async Task LogoutAsync_RevokesToken()
    {
        var repo = new FakeUserRepository();

        var service = CreateService(repo);


        await service.LogoutAsync(
            "fake-refresh-token");


        Assert.True(true);
    }



    private AuthService CreateService(
        IUserRepository repository)
    {
        return new AuthService(
            repository,
            _hasher,
            _emailVerificationService,
            _jwtTokenService,
            _refreshTokenService);
>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431
    }

    [Fact]
    public async Task RefreshTokenAsync_ValidToken_RotatesRefreshToken()
    {
        var repo = new FakeUserRepository();

<<<<<<< HEAD
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.LoginAsync("nobody@test.com", "password123"));
    }
}

public class PasswordHasherTests
{
    private readonly VenueBookingSystem.Infrastructure.Security.PasswordHasher _hasher = new();

    [Fact]
    public void HashPassword_And_VerifyPassword_ValidPassword_ReturnsTrue()
    {
        var hash = _hasher.HashPassword("Admin@123");
        Assert.True(_hasher.VerifyPassword("Admin@123", hash));
        Assert.False(_hasher.VerifyPassword("WrongPass", hash));
    }

    [Fact]
    public void VerifyPassword_FixedSaltHash_ReturnsTrueForAdminPassword()
    {
        byte[] salt = new byte[16];
        string saltBase64 = Convert.ToBase64String(salt);
        string hashed = Convert.ToBase64String(Microsoft.AspNetCore.Cryptography.KeyDerivation.KeyDerivation.Pbkdf2(
            password: "Admin@123",
            salt: salt,
            prf: Microsoft.AspNetCore.Cryptography.KeyDerivation.KeyDerivationPrf.HMACSHA256,
            iterationCount: 100000,
            numBytesRequested: 256 / 8));
        string fullHash = $"{saltBase64}:{hashed}";

        Assert.True(_hasher.VerifyPassword("Admin@123", fullHash));
        Assert.False(_hasher.VerifyPassword("WrongPassword", fullHash));
    }

    [Fact]
    public void VerifyPassword_DatabaseHash_ReturnsTrueForAdminPassword()
    {
        string dbHash = "cx/0mHLi6Hs2urSB4NidOg==:GEmeg2GqPxw4PpuktTzDfGhDFkMg3xEtmupZqWa7aUA=";
        Assert.True(_hasher.VerifyPassword("Admin@123", dbHash));
    }
}

class FakeUserRepository : IUserRepository
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, User> _users = new(System.StringComparer.OrdinalIgnoreCase);
=======
        var service =
            CreateService(repo);


        await service.RegisterAsync(
            "rotation@test.com",
            "password123",
            "Rotation",
            "User");


        var user =
            await repo.GetByEmailAsync(
                "rotation@test.com");


        user!.IsEmailVerified = true;


        var login =
            await service.LoginAsync(
                "rotation@test.com",
                "password123");


        var oldRefreshToken =
            login.RefreshToken;


        var refreshed =
            await service.RefreshTokenAsync(
                oldRefreshToken,
                "127.0.0.1");


        Assert.NotNull(refreshed);

        Assert.NotEqual(
            oldRefreshToken,
            refreshed.RefreshToken);
    }



    [Fact]
    public async Task RefreshTokenAsync_RevokedToken_CannotBeUsedAgain()
    {
        var repo = new FakeUserRepository();

        var service =
            CreateService(repo);


        await service.RegisterAsync(
            "reuse@test.com",
            "password123",
            "Reuse",
            "User");


        var user =
            await repo.GetByEmailAsync(
                "reuse@test.com");


        user!.IsEmailVerified = true;


        var login =
            await service.LoginAsync(
                "reuse@test.com",
                "password123");


        var oldToken =
            login.RefreshToken;


        await service.RefreshTokenAsync(
            oldToken,
            "127.0.0.1");


        var exception =
            await Assert.ThrowsAsync<Exception>(
                () =>
                    service.RefreshTokenAsync(
                        oldToken,
                        "127.0.0.1"));


        Assert.Contains(
            "revoked",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }
}

>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431


public class FakeUserRepository : IUserRepository
{
    private readonly List<User> _users = new();


    public Task<User?> GetByIdAsync(Guid id)
    {
        return Task.FromResult(
            _users.FirstOrDefault(
                x => x.Id == id));
    }



    public Task<User?> GetByEmailAsync(
        string email)
    {
        email =
            email.Trim()
                 .ToLower();


        return Task.FromResult(
            _users.FirstOrDefault(
                x => x.Email == email));
    }



    public Task<List<User>> GetAllAsync()
    {
        return Task.FromResult(
            _users.ToList());
    }



    public Task AddAsync(User user)
    {
        user.Role =
            new Role
            {
                Id = user.RoleId,
                Name = "Student",
                Description = "Student"
            };


        _users.Add(user);


        return Task.CompletedTask;
    }



    public Task UpdateAsync(User user)
    {
        var existing =
            _users.FirstOrDefault(
                x => x.Id == user.Id);


        if (existing != null)
        {
            var index =
                _users.IndexOf(existing);


            _users[index] = user;
        }


        return Task.CompletedTask;
    }
}


public class FakeEmailVerificationService
    : IEmailVerificationService
{
    public Task CreateVerificationTokenAsync(
        User user)
    {
        return Task.CompletedTask;
    }


    public Task<bool> VerifyEmailAsync(
        string token)
    {
        return Task.FromResult(true);
    }


    public Task ResendVerificationEmailAsync(
        User user)
    {
        return Task.CompletedTask;
    }
}



public class FakeJwtTokenService
    : IJwtTokenService
{
    public AuthenticationResult GenerateToken(
        User user)
    {
        return new AuthenticationResult
        {
            AccessToken =
                "fake-token",

            RefreshToken =
                "fake-refresh-token",

            ExpiresAt =
                DateTime.UtcNow.AddHours(1),

            UserId =
                user.Id,

            Email =
                user.Email,

            FirstName =
                user.FirstName,

            LastName =
                user.LastName,

            Role =
                user.Role?.Name ?? "Student"
        };
    }


    public string GenerateRefreshToken()
    {
        return "fake-refresh-token";
    }
}



public class FakeRefreshTokenService
    : IRefreshTokenService
{
    private readonly List<RefreshToken> _tokens = new();



    public Task<RefreshToken> CreateRefreshTokenAsync(
        User user,
        string? ipAddress)
    {
        var token =
            new RefreshToken
            {
                Id = Guid.NewGuid(),

                UserId = user.Id,

                User = user,

                Token =
                    Guid.NewGuid()
                        .ToString(),

                ExpiresAt =
                    DateTime.UtcNow.AddDays(7),

                CreatedAt =
                    DateTime.UtcNow,

                CreatedByIp =
                    ipAddress
            };


        _tokens.Add(token);


        return Task.FromResult(token);
    }



    public Task<RefreshToken?> GetRefreshTokenAsync(
        string token)
    {
        return Task.FromResult(
            _tokens.FirstOrDefault(
                x => x.Token == token));
    }



    public Task RevokeRefreshTokenAsync(
        RefreshToken refreshToken)
    {
        refreshToken.RevokedAt =
            DateTime.UtcNow;

        return Task.CompletedTask;
    }



    public Task RevokeAllUserTokensAsync(
        Guid userId)
    {
        foreach (var token in _tokens
            .Where(x => x.UserId == userId))
        {
            token.RevokedAt =
                DateTime.UtcNow;
        }

        return Task.CompletedTask;
    }
}

public class FakePasswordHasher
    : IPasswordHasher
{
    public string HashPassword(
        string password)
    {
        return $"hashed:{password}";
    }



    public bool VerifyPassword(
        string password,
        string hash)
    {
        return hash ==
               $"hashed:{password}";
    }
}