using System.Threading.Tasks;
using VenueBookingSystem.Application.Services;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Domain.Entities;
using Xunit;

namespace VenueBookingSystem.Tests;

public class AuthServiceTests
{
    private readonly IPasswordHasher _hasher = new FakePasswordHasher();

    [Fact]
    public async Task RegisterAsync_ValidInput_ReturnsUser()
    {
        var repo = new FakeUserRepository();
        var service = new AuthService(repo, _hasher);

        var user = await service.RegisterAsync("test@test.com", "password123", "John", "Doe");

        Assert.NotNull(user);
        Assert.Equal("test@test.com", user.Email);
        Assert.Equal("John", user.FirstName);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ThrowsException()
    {
        var repo = new FakeUserRepository();
        var service = new AuthService(repo, _hasher);

        await service.RegisterAsync("dup@test.com", "password123", "A", "B");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RegisterAsync("dup@test.com", "password123", "A", "B"));
    }

    [Fact]
    public async Task RegisterAsync_ShortPassword_ThrowsException()
    {
        var repo = new FakeUserRepository();
        var service = new AuthService(repo, _hasher);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.RegisterAsync("x@test.com", "short", "A", "B"));
    }

    [Fact]
    public async Task RegisterAsync_EmailCaseInsensitive_ThrowsDuplicate()
    {
        var repo = new FakeUserRepository();
        var service = new AuthService(repo, _hasher);

        await service.RegisterAsync("User@Test.com", "password123", "A", "B");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RegisterAsync("user@test.com", "password123", "A", "B"));
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsUser()
    {
        var repo = new FakeUserRepository();
        var service = new AuthService(repo, _hasher);
        await service.RegisterAsync("login@test.com", "password123", "Jane", "Doe");

        var user = await service.LoginAsync("login@test.com", "password123");

        Assert.NotNull(user);
        Assert.Equal("login@test.com", user.Email);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsException()
    {
        var repo = new FakeUserRepository();
        var service = new AuthService(repo, _hasher);
        await service.RegisterAsync("login2@test.com", "password123", "A", "B");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.LoginAsync("login2@test.com", "wrongpassword"));
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ThrowsException()
    {
        var repo = new FakeUserRepository();
        var service = new AuthService(repo, _hasher);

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

    public Task AddAsync(User user) { _users[user.Email] = user; return Task.CompletedTask; }
    public Task<User?> GetByEmailAsync(string email) { _users.TryGetValue(email, out var u); return Task.FromResult(u); }
}

class FakePasswordHasher : IPasswordHasher
{
    public string HashPassword(string password) => $"hashed:{password}";
    public bool VerifyPassword(string password, string hash) => hash == $"hashed:{password}";
}
