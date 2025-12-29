using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel.DataAnnotations;
using WebsiteMonitor.Data;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;
using Xunit;

namespace WebsiteMonitor.Tests;

public class WebsiteServiceTests
{
    private readonly ApplicationDbContext _context;
    private readonly WebsiteService _websiteService;

    public WebsiteServiceTests()
    {
        // Create in-memory database
        var serviceProvider = new ServiceCollection()
            .AddEntityFrameworkInMemoryDatabase()
            .BuildServiceProvider();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase("WebsiteMonitorTest")
            .UseInternalServiceProvider(serviceProvider)
            .Options;

        _context = new ApplicationDbContext(options);
        _websiteService = new WebsiteService(_context);

        // Seed test data
        SeedTestData();
    }

    private void SeedTestData()
    {
        // Clear existing data
        _context.Database.EnsureDeleted();
        _context.Database.EnsureCreated();

        // Create test users
        var adminUser = new User
        {
            Id = 1,
            Username = "admin",
            Role = "Admin"
        };

        var regularUser = new User
        {
            Id = 2,
            Username = "user",
            Role = "User"
        };

        _context.Users.AddRange(adminUser, regularUser);

        // Create test websites
        var websites = new List<Website>
        {
            new Website
            {
                Id = 1,
                Name = "Admin Website 1",
                Url = "https://admin1.example.com",
                Method = "GET",
                UserId = 1,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            },
            new Website
            {
                Id = 2,
                Name = "Admin Website 2",
                Url = "https://admin2.example.com",
                Method = "HEAD",
                UserId = 1,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            },
            new Website
            {
                Id = 3,
                Name = "User Website 1",
                Url = "https://user1.example.com",
                Method = "GET",
                UserId = 2,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            },
            new Website
            {
                Id = 4,
                Name = "User Website 2",
                Url = "https://user2.example.com",
                Method = "HEAD",
                UserId = 2,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            }
        };

        _context.Websites.AddRange(websites);
        _context.SaveChanges();
    }

    [Fact]
    public async Task GetWebsiteByIdAsync_ReturnsCorrectWebsite()
    {
        // Act
        var website = await _websiteService.GetWebsiteByIdAsync(1);

        // Assert
        Assert.NotNull(website);
        Assert.Equal(1, website.Id);
        Assert.Equal("Admin Website 1", website.Name);
    }

    [Fact]
    public async Task GetWebsiteByIdAsync_ReturnsNullForNonExistentId()
    {
        // Act
        var website = await _websiteService.GetWebsiteByIdAsync(999);

        // Assert
        Assert.Null(website);
    }

    [Fact]
    public async Task GetWebsitesByUserIdAsync_ReturnsOnlyUsersWebsites()
    {
        // Act
        var websites = await _websiteService.GetWebsitesByUserIdAsync(2);

        // Assert
        Assert.NotNull(websites);
        Assert.Equal(2, websites.Count);
        Assert.All(websites, w => Assert.Equal(2, w.UserId));
        Assert.Contains(websites, w => w.Name == "User Website 1");
        Assert.Contains(websites, w => w.Name == "User Website 2");
    }

    [Fact]
    public async Task GetAllWebsitesAsync_ReturnsAllWebsites()
    {
        // Act
        var websites = await _websiteService.GetAllWebsitesAsync();

        // Assert
        Assert.NotNull(websites);
        Assert.Equal(4, websites.Count);
    }

    [Fact]
    public async Task GetWebsitesForUserAsync_AdminSeesAllWebsites()
    {
        // Act
        var websites = await _websiteService.GetWebsitesForUserAsync(1, "Admin");

        // Assert
        Assert.NotNull(websites);
        Assert.Equal(4, websites.Count);
    }

    [Fact]
    public async Task GetWebsitesForUserAsync_UserSeesOnlyOwnWebsites()
    {
        // Act
        var websites = await _websiteService.GetWebsitesForUserAsync(2, "User");

        // Assert
        Assert.NotNull(websites);
        Assert.Equal(2, websites.Count);
        Assert.All(websites, w => Assert.Equal(2, w.UserId));
    }

    [Fact]
    public async Task CreateWebsiteAsync_CreatesNewWebsite()
    {
        // Arrange
        var newWebsite = new Website
        {
            Name = "New Test Website",
            Url = "https://new.example.com",
            Method = "GET",
            CheckIntervalMinutes = 10,
            UserId = 2
        };

        // Act
        var result = await _websiteService.CreateWebsiteAsync(newWebsite);

        // Assert
        Assert.True(result);
        
        // Verify website was created
        var createdWebsite = await _websiteService.GetWebsiteByIdAsync(newWebsite.Id);
        Assert.NotNull(createdWebsite);
        Assert.Equal("New Test Website", createdWebsite.Name);
        Assert.Equal("Unknown", createdWebsite.LastCheckStatus);
        Assert.True(createdWebsite.CreatedAt > DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task UpdateWebsiteAsync_UpdatesExistingWebsite()
    {
        // Arrange
        var websiteToUpdate = new Website
        {
            Id = 1,
            Name = "Updated Name",
            Url = "https://updated.example.com",
            Method = "HEAD",
            Headers = "{\"User-Agent\": \"Test\"}",
            CheckIntervalMinutes = 30,
            IsActive = false,
            UserId = 1 // Preserve original user ID
        };

        // Act
        var result = await _websiteService.UpdateWebsiteAsync(websiteToUpdate);

        // Assert
        Assert.True(result);
        
        // Verify website was updated
        var updatedWebsite = await _websiteService.GetWebsiteByIdAsync(1);
        Assert.NotNull(updatedWebsite);
        Assert.Equal("Updated Name", updatedWebsite.Name);
        Assert.Equal("https://updated.example.com", updatedWebsite.Url);
        Assert.Equal("HEAD", updatedWebsite.Method);
        Assert.Equal("{\"User-Agent\": \"Test\"}", updatedWebsite.Headers);
        Assert.Equal(30, updatedWebsite.CheckIntervalMinutes);
        Assert.False(updatedWebsite.IsActive);
    }

    [Fact]
    public async Task UpdateWebsiteAsync_ReturnsFalseForNonExistentWebsite()
    {
        // Arrange
        var nonExistentWebsite = new Website
        {
            Id = 999,
            Name = "Non Existent",
            Url = "https://nonexistent.example.com",
            Method = "GET"
        };

        // Act
        var result = await _websiteService.UpdateWebsiteAsync(nonExistentWebsite);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task DeleteWebsiteAsync_DeletesExistingWebsite()
    {
        // Act
        var result = await _websiteService.DeleteWebsiteAsync(1);

        // Assert
        Assert.True(result);
        
        // Verify website was deleted
        var deletedWebsite = await _websiteService.GetWebsiteByIdAsync(1);
        Assert.Null(deletedWebsite);
    }

    [Fact]
    public async Task DeleteWebsiteAsync_ReturnsFalseForNonExistentWebsite()
    {
        // Act
        var result = await _websiteService.DeleteWebsiteAsync(999);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task UpdateWebsiteStatusAsync_UpdatesStatusCorrectly()
    {
        // Arrange
        var websiteId = 1;
        var status = "Up";
        var responseTimeMs = 150L;

        // Act
        await _websiteService.UpdateWebsiteStatusAsync(websiteId, status, responseTimeMs);

        // Assert
        var website = await _websiteService.GetWebsiteByIdAsync(websiteId);
        Assert.NotNull(website);
        Assert.Equal("Up", website.LastCheckStatus);
        Assert.Equal(150L, website.LastResponseTimeMs);
        Assert.True(website.LastCheckedAt > DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task UpdateWebsiteStatusAsync_DoesNothingForNonExistentWebsite()
    {
        // Arrange
        var nonExistentWebsiteId = 999;

        // Act
        await _websiteService.UpdateWebsiteStatusAsync(nonExistentWebsiteId, "Up", 100);

        // Assert - No exception should be thrown
        Assert.True(true);
    }

    [Fact]
    public void WebsiteModel_Validation_ValidatesJsonHeaders()
    {
        // Arrange
        var website = new Website
        {
            Name = "Test",
            Url = "https://example.com",
            Method = "GET",
            Headers = "invalid json"
        };

        // Act
        var validationResults = website.Validate(new ValidationContext(website)).ToList();

        // Assert
        Assert.NotEmpty(validationResults);
        Assert.Contains(validationResults, vr => vr.MemberNames.Contains("Headers"));
    }

    [Fact]
    public void WebsiteModel_Validation_AcceptsValidJsonHeaders()
    {
        // Arrange
        var website = new Website
        {
            Name = "Test",
            Url = "https://example.com",
            Method = "GET",
            Headers = "{\"User-Agent\": \"Test\"}"
        };

        // Act
        var validationResults = website.Validate(new ValidationContext(website)).ToList();

        // Assert
        Assert.Empty(validationResults);
    }

    [Fact]
    public void WebsiteModel_Validation_ValidatesUrlFormat()
    {
        // Arrange
        var website = new Website
        {
            Name = "Test",
            Url = "not-a-valid-url",
            Method = "GET"
        };

        // Act
        var validationResults = website.Validate(new ValidationContext(website)).ToList();

        // Assert
        Assert.NotEmpty(validationResults);
        Assert.Contains(validationResults, vr => vr.MemberNames.Contains("Url"));
    }

    [Fact]
    public void WebsiteModel_GetHeaders_ReturnsNullForEmptyHeaders()
    {
        // Arrange
        var website = new Website { Headers = null };

        // Act
        var headers = website.GetHeaders();

        // Assert
        Assert.Null(headers);
    }

    [Fact]
    public void WebsiteModel_GetHeaders_ReturnsDictionaryForValidJson()
    {
        // Arrange
        var website = new Website 
        { 
            Headers = "{\"User-Agent\": \"Test\", \"Accept\": \"application/json\"}" 
        };

        // Act
        var headers = website.GetHeaders();

        // Assert
        Assert.NotNull(headers);
        Assert.Equal(2, headers.Count);
        Assert.Equal("Test", headers["User-Agent"]);
        Assert.Equal("application/json", headers["Accept"]);
    }

    [Fact]
    public void WebsiteModel_SetHeaders_SerializesDictionaryToJson()
    {
        // Arrange
        var website = new Website();
        var headers = new Dictionary<string, string>
        {
            ["User-Agent"] = "Test",
            ["Accept"] = "application/json"
        };

        // Act
        website.SetHeaders(headers);

        // Assert
        Assert.NotNull(website.Headers);
        var deserialized = website.GetHeaders();
        Assert.NotNull(deserialized);
        Assert.Equal("Test", deserialized["User-Agent"]);
        Assert.Equal("application/json", deserialized["Accept"]);
    }
}