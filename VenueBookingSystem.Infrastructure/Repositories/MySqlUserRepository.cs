using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Repositories
{
    public class MySqlUserRepository : IUserRepository
    {
        private readonly string _connectionString;
        private readonly IPasswordHasher _passwordHasher;

        public MySqlUserRepository(IConfiguration configuration, IPasswordHasher passwordHasher)
        {
            _connectionString = configuration.GetConnectionString("MySql")
                ?? throw new InvalidOperationException("Connection string 'MySql' was not found.");
            _passwordHasher = passwordHasher;
        }

        public async Task InitializeAsync()
        {
            var builder = new MySqlConnectionStringBuilder(_connectionString);
            var databaseName = string.IsNullOrWhiteSpace(builder.Database) ? "vbs01" : builder.Database;

            if (!Regex.IsMatch(databaseName, @"^[a-zA-Z0-9_]+$"))
            {
                throw new InvalidOperationException($"Invalid database name identifier: '{databaseName}'.");
            }

            await using var initializationConnection = await CreateOpenConnectionAsync("mysql");

            await using var createDatabaseCommand = new MySqlCommand($"CREATE DATABASE IF NOT EXISTS `{databaseName}`;", initializationConnection);
            await createDatabaseCommand.ExecuteNonQueryAsync();

            await using var connection = await CreateOpenConnectionAsync(databaseName);

            const string createTableSql = @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id CHAR(36) PRIMARY KEY,
                    Email VARCHAR(255) NOT NULL UNIQUE,
                    PasswordHash VARCHAR(255) NOT NULL,
                    FirstName VARCHAR(100) NOT NULL,
                    LastName VARCHAR(100) NOT NULL,
                    Role VARCHAR(50) NOT NULL DEFAULT 'Student',
                    IsEmailVerified BOOLEAN NOT NULL DEFAULT FALSE,
                    FailedLoginAttempts INT NOT NULL DEFAULT 0,
                    LockoutEnd DATETIME NULL,
                    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                );";

            await using var createTableCommand = new MySqlCommand(createTableSql, connection);
            await createTableCommand.ExecuteNonQueryAsync();

            await SeedDefaultUsersAsync(connection);
        }

        private async Task SeedDefaultUsersAsync(MySqlConnection connection)
        {
            await UpsertUserAsync(connection, "11111111-1111-1111-1111-111111111111", "admin@university.edu", "Admin@123", "Alice", "Johnson", "Admin");
            await UpsertUserAsync(connection, "22222222-2222-2222-2222-222222222222", "lecturer1@university.edu", "Admin@123", "Sarah", "Lecturer", "Lecturer");
        }

        private async Task UpsertUserAsync(MySqlConnection connection, string id, string email, string password, string firstName, string lastName, string role)
        {
            const string sql = @"
                INSERT INTO Users (Id, Email, PasswordHash, FirstName, LastName, Role)
                VALUES (@Id, @Email, @PasswordHash, @FirstName, @LastName, @Role)
                ON DUPLICATE KEY UPDATE
                    PasswordHash = VALUES(PasswordHash),
                    FirstName = VALUES(FirstName),
                    LastName = VALUES(LastName),
                    Role = VALUES(Role);";

            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);
            command.Parameters.AddWithValue("@Email", email);
            command.Parameters.AddWithValue("@PasswordHash", _passwordHasher.HashPassword(password));
            command.Parameters.AddWithValue("@FirstName", firstName);
            command.Parameters.AddWithValue("@LastName", lastName);
            command.Parameters.AddWithValue("@Role", role);

            await command.ExecuteNonQueryAsync();
        }

        public async Task AddAsync(User user)
        {
            await using var connection = await CreateOpenConnectionAsync();

            const string sql = @"
                INSERT INTO Users (Id, Email, PasswordHash, FirstName, LastName, Role)
                VALUES (@Id, @Email, @PasswordHash, @FirstName, @LastName, @Role);";

            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", user.Id.ToString());
            command.Parameters.AddWithValue("@Email", user.Email);
            command.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);
            command.Parameters.AddWithValue("@FirstName", user.FirstName);
            command.Parameters.AddWithValue("@LastName", user.LastName);
            command.Parameters.AddWithValue("@Role", user.Role?.Name ?? "Student");

            await command.ExecuteNonQueryAsync();
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            await using var connection = await CreateOpenConnectionAsync();
            const string sql = @"
                SELECT Id, Email, PasswordHash, FirstName, LastName, Role
                FROM Users
                WHERE Email = @Email
                LIMIT 1;";

            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Email", email);

            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return null;

            var idValue = reader.GetValue(reader.GetOrdinal("Id"));
            Guid id = idValue is Guid g ? g : Guid.Parse(idValue.ToString()!);
            var roleName = reader.IsDBNull(reader.GetOrdinal("Role")) ? "Student" : reader.GetString("Role");
            return new User
            {
                Id = id,
                Email = reader.GetString("Email"),
                PasswordHash = reader.GetString("PasswordHash"),
                FirstName = reader.GetString("FirstName"),
                LastName = reader.GetString("LastName"),
                RoleId = 2,
                Role = new Role { Id = 2, Name = roleName, Description = roleName }
            };
        }

        public async Task<User?> GetByIdAsync(Guid id)
        {
            await using var connection = await CreateOpenConnectionAsync();
            const string sql = @"
                SELECT Id, Email, PasswordHash, FirstName, LastName, Role
                FROM Users
                WHERE Id = @Id
                LIMIT 1;";

            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id.ToString());

            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return null;

            var roleName = reader.IsDBNull(reader.GetOrdinal("Role")) ? "Student" : reader.GetString("Role");
            return new User
            {
                Id = id,
                Email = reader.GetString("Email"),
                PasswordHash = reader.GetString("PasswordHash"),
                FirstName = reader.GetString("FirstName"),
                LastName = reader.GetString("LastName"),
                RoleId = 2,
                Role = new Role { Id = 2, Name = roleName, Description = roleName }
            };
        }

        public async Task<System.Collections.Generic.List<User>> GetAllAsync()
        {
            await using var connection = await CreateOpenConnectionAsync();
            const string sql = "SELECT Id, Email, PasswordHash, FirstName, LastName, Role FROM Users;";
            await using var command = new MySqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            var list = new System.Collections.Generic.List<User>();
            while (await reader.ReadAsync())
            {
                var idValue = reader.GetValue(reader.GetOrdinal("Id"));
                Guid id = idValue is Guid g ? g : Guid.Parse(idValue.ToString()!);
                var roleName = reader.IsDBNull(reader.GetOrdinal("Role")) ? "Student" : reader.GetString("Role");
                list.Add(new User
                {
                    Id = id,
                    Email = reader.GetString("Email"),
                    PasswordHash = reader.GetString("PasswordHash"),
                    FirstName = reader.GetString("FirstName"),
                    LastName = reader.GetString("LastName"),
                    RoleId = 2,
                    Role = new Role { Id = 2, Name = roleName, Description = roleName }
                });
            }
            return list;
        }

        public async Task UpdateAsync(User user)
        {
            await using var connection = await CreateOpenConnectionAsync();
            const string sql = @"
                UPDATE Users
                SET Email = @Email, PasswordHash = @PasswordHash, FirstName = @FirstName, LastName = @LastName, Role = @Role
                WHERE Id = @Id;";

            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", user.Id.ToString());
            command.Parameters.AddWithValue("@Email", user.Email);
            command.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);
            command.Parameters.AddWithValue("@FirstName", user.FirstName);
            command.Parameters.AddWithValue("@LastName", user.LastName);
            command.Parameters.AddWithValue("@Role", user.Role?.Name ?? "Student");

            await command.ExecuteNonQueryAsync();
        }

        public async Task DeleteAsync(User user)
        {
            await using var connection = await CreateOpenConnectionAsync();
            const string sql = "DELETE FROM Users WHERE Id = @Id;";

            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", user.Id.ToString());

            await command.ExecuteNonQueryAsync();
        }

        private async Task<MySqlConnection> CreateOpenConnectionAsync(string? database = null)
        {
            var builder = new MySqlConnectionStringBuilder(_connectionString);
            if (!string.IsNullOrEmpty(database))
            {
                builder.Database = database;
            }
            else if (string.IsNullOrWhiteSpace(builder.Database))
            {
                builder.Database = "vbs01";
            }

            var connection = new MySqlConnection(builder.ConnectionString);
            await connection.OpenAsync();
            return connection;
        }
    }
}
