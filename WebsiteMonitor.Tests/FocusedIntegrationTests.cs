using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebsiteMonitor.Data;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Tests;

public class FocusedIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private readonly ApplicationDbContext _dbContext;

    public FocusedIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _dbContext = factory.Services.CreateScope().ServiceProvider.GetRequiredService<ApplicationDbContext>();
    }

    [Fact]
    public async Task Database_ShouldBeSeeded_WithTestData()
    {
        // Arrange & Act
        var users = await _dbContext.Users.ToListAsync();
        var websites = await _dbContext.Websites.ToListAsync();

        // Assert
        users.Should().HaveCount(2);
        users.Should().Contain(u => u.Username == "admin");
        users.Should().Contain(u => u.Username == "user");
        
        websites.Should().HaveCount(3);
        websites.Should().Contain(w => w.Name == "Google");
        websites.Should().Contain(w => w.Name == "GitHub");
        websites.Should().Contain(w => w.Name == "Stack Overflow");
    }

    [Fact]
    public async Task AuthService_ShouldValidateAdminCredentials()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();

        // Act
        var user = await authService.AuthenticateAsync("admin", "!$3cur3");

        // Assert
        user.Should().NotBeNull();
        user.Username.Should().Be("admin");
        user.Role.Should().Be("Admin");
    }

    [Fact]
    public async Task AuthService_ShouldRejectInvalidCredentials()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();

        // Act
        var user = await authService.AuthenticateAsync("admin", "wrongpassword");

        // Assert
        user.Should().BeNull();
    }

    [Fact]
    public async Task WebsiteService_ShouldReturnWebsites_ForUser()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var websiteService = scope.ServiceProvider.GetRequiredService<IWebsiteService>();
        var user = await _dbContext.Users.FirstAsync(u => u.Username == "user");

        // Act
        var websites = await websiteService.GetWebsitesForUserAsync(user.Id, user.Role);

        // Assert
        websites.Should().HaveCount(1);
        websites.First().Name.Should().Be("Stack Overflow");
        websites.First().UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task WebsiteService_ShouldReturnAllWebsites_ForAdmin()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var websiteService = scope.ServiceProvider.GetRequiredService<IWebsiteService>();
        var admin = await _dbContext.Users.FirstAsync(u => u.Username == "admin");

        // Act
        var websites = await websiteService.GetWebsitesForUserAsync(admin.Id, admin.Role);

        // Assert
        websites.Should().HaveCount(3); // Admin can see all websites
    }

    [Fact]
    public async Task UserService_ShouldCreateNewUser()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
        
        var newUser = new User
        {
            Username = "testuser",
            Email = "testuser@example.com",
            Role = "User",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        // Act
        var (success, error) = await userService.CreateUserAsync(newUser, "TestPassword123!");

        // Assert
        success.Should().BeTrue($"User creation failed: {error}");
        error.Should().BeNullOrEmpty();
        
        // Verify user was created
        var createdUser = await _dbContext.Users.FirstOrDefaultAsync(u => u.Username == "testuser");
        createdUser.Should().NotBeNull();
        createdUser.Email.Should().Be("testuser@example.com");
        createdUser.Role.Should().Be("User");
    }

    [Fact]
    public async Task PasswordValidator_ShouldValidatePasswordStrength()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var passwordValidator = scope.ServiceProvider.GetRequiredService<IPasswordValidator>();

        // Act & Assert
        var weakResult = passwordValidator.Validate("weak");
        weakResult.IsValid.Should().BeFalse();
        
        var strongResult = passwordValidator.Validate("StrongPassword123!");
        strongResult.IsValid.Should().BeTrue($"Password validation failed: {strongResult.ErrorMessage}");
    }

    [Fact]
    public async Task HttpCheckerService_ShouldPerformQuickHealthCheck()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var httpCheckerService = scope.ServiceProvider.GetRequiredService<IHttpCheckerService>();

        // Act - test with a known working website
        var result = await httpCheckerService.QuickHealthCheckAsync("https://httpbin.org/status/200");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task HttpCheckerService_ShouldHandleFailedHealthChecks()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var httpCheckerService = scope.ServiceProvider.GetRequiredService<IHttpCheckerService>();

        // Act - test with a non-existent website
        var result = await httpCheckerService.QuickHealthCheckAsync("https://nonexistent-domain-12345.com");

        // Assert
        result.Should().BeFalse();
    }
}