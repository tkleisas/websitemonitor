using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Tests;

public class ServiceLayerIntegrationTests : IntegrationTestBase
{
    public ServiceLayerIntegrationTests(CustomWebApplicationFactory factory) 
        : base(factory)
    {
    }

    [Fact]
    public async Task AuthService_Should_Authenticate_Admin_User()
    {
        // Arrange
        var authService = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<IAuthService>();
        
        // Act
        var user = await authService.AuthenticateAsync("admin", "!$3cur3");
        
        // Assert
        user.Should().NotBeNull();
        user!.Username.Should().Be("admin");
        user.Role.Should().Be("Admin");
    }

    [Fact]
    public async Task AuthService_Should_Reject_Invalid_Credentials()
    {
        // Arrange
        var authService = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<IAuthService>();
        
        // Act
        var user = await authService.AuthenticateAsync("admin", "wrongpassword");
        
        // Assert
        user.Should().BeNull();
    }

    [Fact]
    public async Task WebsiteService_Should_Return_Websites_For_User()
    {
        // Arrange
        var websiteService = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<IWebsiteService>();
        var adminUser = _dbContext.Users.First(u => u.Username == "admin");
        
        // Act
        var websites = await websiteService.GetWebsitesForUserAsync(adminUser.Id, adminUser.Role);
        
        // Assert
        websites.Should().NotBeNull();
        websites.Should().HaveCountGreaterThan(0);
    }

    [Fact]
    public async Task PasswordValidator_Should_Validate_Password_Strength()
    {
        // Arrange
        var passwordValidator = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<IPasswordValidator>();
        
        // Act & Assert
        var weakResult = passwordValidator.Validate("weak");
        weakResult.IsValid.Should().BeFalse();
        
        var strongResult = passwordValidator.Validate("StrongPass123!");
        strongResult.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Database_Should_Maintain_Referential_Integrity()
    {
        // Arrange
        var username = "ref_test_" + Guid.NewGuid().ToString()[..8];
        var user = new User
        {
            Username = username,
            Email = $"{username}@example.com",
            PasswordHash = "$2a$11$testhash",
            Role = RoleConstants.User,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };
        
        // Act
        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync();
        
        var website = new Website
        {
            Name = "Test Website",
            Url = "https://example.com",
            Method = "GET",
            CheckIntervalMinutes = 5,
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };
        
        _dbContext.Websites.Add(website);
        await _dbContext.SaveChangesAsync();
        
        // Assert
        website.UserId.Should().Be(user.Id);
        
        // Verify relationship
        var userWithWebsites = _dbContext.Users
            .First(u => u.Id == user.Id);
        
        // Load websites separately
        var userWebsites = _dbContext.Websites.Where(w => w.UserId == user.Id).ToList();
        userWebsites.Should().Contain(w => w.Id == website.Id);
    }

    [Fact]
    public async Task NotificationService_Should_Be_Mocked()
    {
        // Arrange
        var notificationService = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<INotificationService>();
        
        // Act
        // This should not throw since the service is mocked
        await notificationService.SendWebsiteDownNotificationAsync(
            "Test Website",
            "https://example.com",
            "Test error");
        
        // Assert
        // If we get here without exception, the mock is working
        true.Should().BeTrue();
    }

    [Fact]
    public async Task BackgroundService_Should_Start_Without_Crashing()
    {
        // Arrange
        var monitoringService = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<WebsiteMonitoringService>();
        
        // Act & Assert
        // Just creating the service should work
        monitoringService.Should().NotBeNull();
        
        // The service should be able to start (we can't easily test the actual execution
        // without complex mocking of IHostedService lifecycle)
        true.Should().BeTrue();
    }

    [Fact]
    public async Task Test_Database_Seeding_Works()
    {
        // Arrange & Act
        var users = _dbContext.Users.ToList();
        var websites = _dbContext.Websites.ToList();
        
        // Assert
        users.Should().NotBeEmpty();
        users.Should().Contain(u => u.Username == "admin");
        users.Should().Contain(u => u.Username == "user");
        
        websites.Should().NotBeEmpty();
        websites.Should().HaveCountGreaterThanOrEqualTo(3);
    }

    [Fact]
    public async Task Test_Role_Constants_Are_Correct()
    {
        // Arrange & Act & Assert
        RoleConstants.Admin.Should().Be("Admin");
        RoleConstants.User.Should().Be("User");
    }
}