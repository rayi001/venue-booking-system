using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Services;
using VenueBookingSystem.Domain.Entities;
using Xunit;

namespace VenueBookingSystem.Tests;

public class UserServiceTests
{
    [Fact]
    public async Task GetAllUsersAsync_ReturnsUsers()
    {
        var repository =
            new FakeUserRepositoryForUserService();

        repository.Users.Add(CreateUser());

        var service =
            new UserService(repository);

        var result =
            await service.GetAllUsersAsync();

        Assert.Single(result);
    }


    [Fact]
    public async Task GetUserByIdAsync_ExistingUser_ReturnsUser()
    {
        var repository =
            new FakeUserRepositoryForUserService();

        var user =
            CreateUser();

        repository.Users.Add(user);

        var service =
            new UserService(repository);

        var result =
            await service.GetUserByIdAsync(user.Id);

        Assert.Equal(user.Id, result.Id);
    }


    [Fact]
    public async Task GetUserByIdAsync_InvalidId_ThrowsException()
    {
        var repository =
            new FakeUserRepositoryForUserService();

        var service =
            new UserService(repository);

        await Assert.ThrowsAsync<Exception>(() =>
            service.GetUserByIdAsync(Guid.NewGuid()));
    }


    [Fact]
    public async Task UpdateUserAsync_ValidData_UpdatesUser()
    {
        var repository =
            new FakeUserRepositoryForUserService();

        var user =
            CreateUser();

        repository.Users.Add(user);

        var service =
            new UserService(repository);

        var result =
            await service.UpdateUserAsync(
                user.Id,
                "Updated",
                "Name",
                "updated@test.com");

        Assert.Equal(
            "Updated",
            result.FirstName);

        Assert.Equal(
            "updated@test.com",
            result.Email);
    }


    [Fact]
    public async Task UpdateUserStatusAsync_ChangesStatus()
    {
        var repository =
            new FakeUserRepositoryForUserService();

        var user =
            CreateUser();

        repository.Users.Add(user);

        var service =
            new UserService(repository);

        await service.UpdateUserStatusAsync(
            user.Id,
            false);

        Assert.False(user.IsActive);
    }


    [Fact]
    public async Task DeactivateUserAsync_SetsUserInactive()
    {
        var repository =
            new FakeUserRepositoryForUserService();

        var user =
            CreateUser();

        repository.Users.Add(user);

        var service =
            new UserService(repository);

        await service.DeactivateUserAsync(user.Id);

        Assert.False(user.IsActive);
    }



    private static User CreateUser()
    {
        return new User
        {
            Id = Guid.NewGuid(),

            Email = "user@test.com",

            PasswordHash = "hash",

            FirstName = "John",

            LastName = "Smith",

            RoleId = 2,

            Role = new Role
            {
                Id = 2,
                Name = "Student"
            },

            IsActive = true
        };
    }

    [Fact]
    public async Task UpdateUserAsync_DuplicateEmail_ThrowsException()
    {
        var repository =
            new FakeUserRepositoryForUserService();

        var user1 =
            CreateUser();

        var user2 =
            CreateUser();

        user2.Email =
            "existing@test.com";

        repository.Users.Add(user1);
        repository.Users.Add(user2);


        var service =
            new UserService(repository);


        await Assert.ThrowsAsync<Exception>(() =>
            service.UpdateUserAsync(
                user1.Id,
                "John",
                "Updated",
                "existing@test.com"));
    }



    [Fact]
    public async Task UpdateUserRoleAsync_ValidRole_UpdatesRole()
    {
        var repository =
            new FakeUserRepositoryForUserService();

        var user =
            CreateUser();

        repository.Users.Add(user);


        var service =
            new UserService(repository);


        var result =
            await service.UpdateUserRoleAsync(
                user.Id,
                3);


        Assert.Equal(
            3,
            result.RoleId);
    }



    [Fact]
    public async Task UpdateUserRoleAsync_InvalidRole_ThrowsException()
    {
        var repository =
            new FakeUserRepositoryForUserService();


        var user =
            CreateUser();

        repository.Users.Add(user);


        var service =
            new UserService(repository);


        await Assert.ThrowsAsync<Exception>(() =>
            service.UpdateUserRoleAsync(
                user.Id,
                99));
    }
}



public class FakeUserRepositoryForUserService
    : IUserRepository
{
    public List<User> Users { get; } = new();


    public Task<User?> GetByEmailAsync(string email)
    {
        return Task.FromResult(
            Users.FirstOrDefault(
                x => x.Email == email));
    }


    public Task<User?> GetByIdAsync(Guid id)
    {
        return Task.FromResult(
            Users.FirstOrDefault(
                x => x.Id == id));
    }


    public Task<List<User>> GetAllAsync()
    {
        return Task.FromResult(
            Users.ToList());
    }


    public Task AddAsync(User user)
    {
        Users.Add(user);

        return Task.CompletedTask;
    }


    public Task UpdateAsync(User user)
    {
        return Task.CompletedTask;
    }


    public Task DeleteAsync(User user)
    {
        Users.Remove(user);

        return Task.CompletedTask;
    }


}