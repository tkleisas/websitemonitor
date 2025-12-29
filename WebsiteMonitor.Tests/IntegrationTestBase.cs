using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WebsiteMonitor.Data;
using WebsiteMonitor.Services;
using WebsiteMonitor.Models;
using Moq;

namespace WebsiteMonitor.Tests;

public class IntegrationTestBase : IClassFixture<CustomWebApplicationFactory>
{
    protected readonly CustomWebApplicationFactory _factory;
    protected readonly HttpClient _client;
    protected readonly ApplicationDbContext _dbContext;

    public IntegrationTestBase(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _dbContext = factory.Services.CreateScope().ServiceProvider.GetRequiredService<ApplicationDbContext>();
    }
}

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((context, config) =>
        {
            // Add test configuration
            config.AddJsonFile("appsettings.Test.json", optional: false);
        });

        builder.ConfigureServices(services =>
        {
            // Mock notification service to prevent actual email sending
            var notificationServiceDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(INotificationService));
            
            if (notificationServiceDescriptor != null)
            {
                services.Remove(notificationServiceDescriptor);
            }

            var mockNotificationService = new Mock<INotificationService>();
            mockNotificationService.Setup(x => x.SendWebsiteDownNotificationAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
                .Returns(Task.CompletedTask);
            
            services.AddSingleton(mockNotificationService.Object);
        });

        builder.ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddConsole();
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        // Create the host
        var host = base.CreateHost(builder);
        
        // Ensure database is created and seeded
        using var scope = host.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.Database.EnsureCreated();
        
        // Seed test data
        SeedTestData(dbContext);
        
        return host;
    }

    private void SeedTestData(ApplicationDbContext dbContext)
    {
        // Check if we already have data
        if (!dbContext.Users.Any())
        {
            // Create test users
            var passwordHasher = new PasswordHasher();
            var adminPasswordHash = passwordHasher.HashPassword("!$3cur3"); // Using the actual admin password
            var userPasswordHash = passwordHasher.HashPassword("User123!");
            
            var adminUser = new User
            {
                Username = "admin",
                Email = "admin@example.com",
                PasswordHash = adminPasswordHash,
                Role = "Admin",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var regularUser = new User
            {
                Username = "user",
                Email = "user@example.com",
                PasswordHash = userPasswordHash,
                Role = "User",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            dbContext.Users.AddRange(adminUser, regularUser);
            dbContext.SaveChanges();

            // Create test websites
            var websites = new List<Website>
            {
                new Website
                {
                    Name = "Google",
                    Url = "https://www.google.com",
                    Method = "GET",
                    CheckIntervalMinutes = 1,
                    UserId = adminUser.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                },
                new Website
                {
                    Name = "GitHub",
                    Url = "https://www.github.com",
                    Method = "GET",
                    CheckIntervalMinutes = 2,
                    UserId = adminUser.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                },
                new Website
                {
                    Name = "Stack Overflow",
                    Url = "https://www.stackoverflow.com",
                    Method = "GET",
                    CheckIntervalMinutes = 3,
                    UserId = regularUser.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                }
            };

            dbContext.Websites.AddRange(websites);
            dbContext.SaveChanges();
        }
    }
}