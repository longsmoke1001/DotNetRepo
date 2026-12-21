using Microsoft.EntityFrameworkCore;
using PersonalNotesApi.Data;
using PersonalNotesApi.Models;
using PersonalNotesApi.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace PersonalNotesApi.Tests;

public class AuthServiceTests
{
    private AppDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private IConfiguration GetConfiguration()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "test-secret-key-at-least-32-characters-long",
                ["Jwt:Issuer"] = "PersonalNotesApi",
                ["Jwt:Audience"] = "PersonalNotesApiUsers"
            })
            .Build();

        return config;
    }

    [Fact]
    public async Task Register_ShouldCreateUser()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var config = GetConfiguration();
        var service = new AuthService(config, context);

        // Act
        var user = await service.RegisterAsync("leo", "password123");

        // Assert
        Assert.NotNull(user);
        Assert.Equal("leo", user.Username);
        Assert.Single(context.Users);
        Assert.NotEqual("password123", user.PasswordHash); // Ensure the password is hashed
        Assert.True(BCrypt.Net.BCrypt.Verify("password123", user.PasswordHash));
    }

    [Fact]
    public async Task Register_ShouldReturnNull_IfUsernameExists()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var config = GetConfiguration();
        var service = new AuthService(config, context);

        await service.RegisterAsync("leo", "password123");

        // Act
        var user = await service.RegisterAsync("leo", "password456");

        // Assert
        Assert.Null(user);
    }

    [Fact]
    public async Task Authenticate_ShouldReturnUser_WithCorrectPassword()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var config = GetConfiguration();
        var service = new AuthService(config, context);

        await service.RegisterAsync("leo", "password123");

        // Act
        var user = await service.AuthenticateAsync("leo", "password123");

        // Assert
        Assert.NotNull(user);
        Assert.Equal("leo", user.Username);
    }

    [Fact]
    public async Task Authenticate_ShouldReturnNull_WithWrongPassword()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var config = GetConfiguration();
        var service = new AuthService(config, context);

        await service.RegisterAsync("leo", "password123");

        // Act
        var user = await service.AuthenticateAsync("leo", "wrongpassword");

        // Assert
        Assert.Null(user);
    }

    [Fact]
    public async Task Authenticate_ShouldReturnNull_ForNonExistentUser()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var config = GetConfiguration();
        var service = new AuthService(config, context);

        // Act
        var user = await service.AuthenticateAsync("nonexistent", "password");

        // Assert
        Assert.Null(user);
    }
    [Fact]
    public void GenerateToken_ShouldReturnToken()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var config = GetConfiguration();
        var service = new AuthService(config, context);

        var user = new User { Id = 1, Username = "leo", PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123") };

        // Act
        var token = service.GenerateToken(user);

        // Assert
        Assert.NotNull(token);
        Assert.NotEmpty(token);
        Assert.Equal(3, token.Split('.').Length); // JWT tokens have three parts separated by dots
    }

    [Fact]
    public async Task ChangePasswordAsync_ShouldChangePassword_ForExistingUser()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var config = GetConfiguration();
        var service = new AuthService(config, context);

        var user = await service.RegisterAsync("leo", "password123");

        // Act
        var result = await service.ChangePasswordAsync(user!.Id, "password123", "newpassword456");

        // Assert
        Assert.True(result);

        // Verify that the password has been changed
        var updatedUser = await context.Users.FindAsync(user!.Id);
        Assert.NotNull(updatedUser);
        Assert.True(BCrypt.Net.BCrypt.Verify("newpassword456", updatedUser.PasswordHash));
        Assert.False(BCrypt.Net.BCrypt.Verify("password123", updatedUser.PasswordHash));// Ensure the old password no longer works
    }

    [Fact]
    public async Task ChangePasswordAsync_ShouldReturnFalse_ForNonExistentUser()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var config = GetConfiguration();
        var service = new AuthService(config, context);

        // Act
        var result = await service.ChangePasswordAsync(999, "oldpassword", "newpassword");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ChangePasswordAsync_ShouldReturnFalse_ForIncorrectOldPassword()
    {
        // Arrange
        var context = GetInMemoryDbContext();
        var config = GetConfiguration();
        var service = new AuthService(config, context);

        var user = await service.RegisterAsync("leo", "password123");

        // Act
        var result = await service.ChangePasswordAsync(user!.Id, "wrongoldpassword", "newpassword456");

        // Assert
        Assert.False(result);
        Assert.True(BCrypt.Net.BCrypt.Verify("password123", user.PasswordHash)); // Ensure the password has not changed
    }
    
}