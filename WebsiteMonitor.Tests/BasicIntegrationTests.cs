using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Tests;

public class BasicIntegrationTests : IntegrationTestBase
{
    public BasicIntegrationTests(CustomWebApplicationFactory factory) 
        : base(factory)
    {
    }

    [Fact]
    public async Task LoginPage_ShouldBeAccessible_WithoutAuthentication()
    {
        // Act
        var response = await _client.GetAsync("/Account/Login");

        // Assert
        response.EnsureSuccessStatusCode();
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
    }

    [Fact]
    public async Task Login_WithValidAdminCredentials_ShouldRedirectToDashboard()
    {
        // Arrange
        var loginData = new Dictionary<string, string>
        {
            ["Username"] = "admin",
            ["Password"] = "!$3cur3"
        };
        var content = new FormUrlEncodedContent(loginData);

        // Act
        var response = await _client.PostAsync("/Account/Login", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Be("/Dashboard");
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ShouldReturnError()
    {
        // Arrange
        var loginData = new Dictionary<string, string>
        {
            ["Username"] = "admin",
            ["Password"] = "wrongpassword"
        };
        var content = new FormUrlEncodedContent(loginData);

        // Act
        var response = await _client.PostAsync("/Account/Login", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var responseString = await response.Content.ReadAsStringAsync();
        responseString.Should().Contain("Invalid username or password");
    }

    [Fact]
    public async Task Dashboard_ShouldRequireAuthentication()
    {
        // Act
        var response = await _client.GetAsync("/Dashboard");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Contain("/Account/Login");
    }

    [Fact]
    public async Task CreateUser_ShouldWork_ForAdmin()
    {
        // Arrange - Login as admin
        await LoginAsAdmin();

        var userData = new Dictionary<string, string>
        {
            ["Username"] = "newuser",
            ["Password"] = "Password123!",
            ["ConfirmPassword"] = "Password123!",
            ["Email"] = "newuser@test.com",
            ["Role"] = RoleConstants.User
        };
        var content = new FormUrlEncodedContent(userData);

        // Act
        var response = await _client.PostAsync("/Admin/Users", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Be("/Admin/Users");

        // Verify user was created
        var createdUser = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Username == "newuser");
        createdUser.Should().NotBeNull();
        createdUser!.Email.Should().Be("newuser@test.com");
        createdUser.Role.Should().Be(RoleConstants.User);
    }

    [Fact]
    public async Task CreateWebsite_ShouldWork_ForAuthenticatedUser()
    {
        // Arrange - Create and login as a regular user
        var user = await CreateAndLoginUser("websiteuser", RoleConstants.User);

        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Test Website",
            ["Url"] = "https://example.com",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "5",
            ["Website.UserId"] = user.Id.ToString()
        };
        var content = new FormUrlEncodedContent(websiteData);

        // Act
        var response = await _client.PostAsync("/Websites/Create", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Be("/Websites");

        // Verify website was created
        var createdWebsite = await _dbContext.Websites
            .Include(w => w.User)
            .FirstOrDefaultAsync(w => w.Name == "Test Website");
        createdWebsite.Should().NotBeNull();
        createdWebsite!.Url.Should().Be("https://example.com");
        createdWebsite.Method.Should().Be("GET");
        createdWebsite.CheckIntervalMinutes.Should().Be(5);
        createdWebsite.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task Admin_CanSeeAllWebsites()
    {
        // Arrange - Create users and websites
        var user1 = await CreateUser("user1", RoleConstants.User);
        var user2 = await CreateUser("user2", RoleConstants.User);

        var websites = new[]
        {
            new Website
            {
                Name = "User1 Website",
                Url = "https://user1.com",
                Method = "GET",
                Headers = "{}",
                CheckIntervalMinutes = 5,
                UserId = user1.Id,
                CreatedAt = DateTime.UtcNow
            },
            new Website
            {
                Name = "User2 Website",
                Url = "https://user2.com",
                Method = "HEAD",
                Headers = "{}",
                CheckIntervalMinutes = 10,
                UserId = user2.Id,
                CreatedAt = DateTime.UtcNow
            }
        };
        _dbContext.Websites.AddRange(websites);
        await _dbContext.SaveChangesAsync();

        // Login as admin
        await LoginAsAdmin();

        // Act
        var response = await _client.GetAsync("/Websites");

        // Assert
        response.EnsureSuccessStatusCode();
        var responseString = await response.Content.ReadAsStringAsync();
        responseString.Should().Contain("User1 Website");
        responseString.Should().Contain("User2 Website");
    }

    [Fact]
    public async Task RegularUser_CanOnlySeeOwnWebsites()
    {
        // Arrange - Create users and websites
        var user1 = await CreateUser("user1", RoleConstants.User);
        var user2 = await CreateUser("user2", RoleConstants.User);

        var websites = new[]
        {
            new Website
            {
                Name = "User1 Website",
                Url = "https://user1.com",
                Method = "GET",
                Headers = "{}",
                CheckIntervalMinutes = 5,
                UserId = user1.Id,
                CreatedAt = DateTime.UtcNow
            },
            new Website
            {
                Name = "User2 Website",
                Url = "https://user2.com",
                Method = "HEAD",
                Headers = "{}",
                CheckIntervalMinutes = 10,
                UserId = user2.Id,
                CreatedAt = DateTime.UtcNow
            }
        };
        _dbContext.Websites.AddRange(websites);
        await _dbContext.SaveChangesAsync();

        // Login as user1
        await LoginAsUser("user1", "password123");

        // Act
        var response = await _client.GetAsync("/Websites");

        // Assert
        response.EnsureSuccessStatusCode();
        var responseString = await response.Content.ReadAsStringAsync();
        responseString.Should().Contain("User1 Website");
        responseString.Should().NotContain("User2 Website");
    }

    private async Task<User> CreateUser(string username, string role)
    {
        var user = new User
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            Role = role,
            Email = $"{username}@test.com",
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync();
        return user;
    }

    private async Task<User> CreateAndLoginUser(string username, string role)
    {
        var user = await CreateUser(username, role);
        await LoginAsUser(username, "Password123!");
        return user;
    }

    private async Task LoginAsAdmin()
    {
        var loginData = new Dictionary<string, string>
        {
            ["Username"] = "admin",
            ["Password"] = "!$3cur3"
        };
        var loginContent = new FormUrlEncodedContent(loginData);
        await _client.PostAsync("/Account/Login", loginContent);
    }

    private async Task LoginAsUser(string username, string password)
    {
        var loginData = new Dictionary<string, string>
        {
            ["Username"] = username,
            ["Password"] = password
        };
        var loginContent = new FormUrlEncodedContent(loginData);
        await _client.PostAsync("/Account/Login", loginContent);
    }
}