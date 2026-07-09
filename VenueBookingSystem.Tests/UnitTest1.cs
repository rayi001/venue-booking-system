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

        await Assert.ThrowsAsync<Exception>(() =>
            service.RegisterAsync("dup@test.com", "password123", "A", "B"));
    }

    [Fact]
    public async Task RegisterAsync_ShortPassword_ThrowsException()
    {
        var repo = new FakeUserRepository();
        var service = new AuthService(repo, _hasher);

        await Assert.ThrowsAsync<Exception>(() =>
            service.RegisterAsync("x@test.com", "short", "A", "B"));
    }

    [Fact]
    public async Task RegisterAsync_EmailCaseInsensitive_ThrowsDuplicate()
    {
        var repo = new FakeUserRepository();
        var service = new AuthService(repo, _hasher);

        await service.RegisterAsync("User@Test.com", "password123", "A", "B");

        await Assert.ThrowsAsync<Exception>(() =>
            service.RegisterAsync("user@test.com", "password123", "A", "B"));
    }
}

// --- Fakes ---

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
