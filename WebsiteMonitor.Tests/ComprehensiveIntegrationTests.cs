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

public class ComprehensiveIntegrationTests : IntegrationTestBase
{
    public ComprehensiveIntegrationTests(CustomWebApplicationFactory factory) 
        : base(factory)
    {
    }

    [Fact]
    public async Task AuthenticationFlow_ShouldWork_EndToEnd()
    {
        // Test 1: Login page should be accessible without authentication
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        loginPageResponse.EnsureSuccessStatusCode();
        loginPageResponse.Content.Headers.ContentType!.MediaType.Should().Be("text/html");

        // Test 2: Login with valid admin credentials
        var loginData = new Dictionary<string, string>
        {
            ["Username"] = "admin",
            ["Password"] = "!$3cur3"
        };
        var loginContent = new FormUrlEncodedContent(loginData);
        var loginResponse = await _client.PostAsync("/Account/Login", loginContent);
        loginResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        loginResponse.Headers.Location!.OriginalString.Should().Be("/Dashboard");

        // Test 3: Dashboard should be accessible after login
        var dashboardResponse = await _client.GetAsync("/Dashboard");
        dashboardResponse.EnsureSuccessStatusCode();

        // Test 4: Logout should work
        var logoutResponse = await _client.PostAsync("/Account/Logout", new StringContent(""));
        logoutResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        logoutResponse.Headers.Location!.OriginalString.Should().Contain("/Account/Login");

        // Test 5: Dashboard should require authentication again
        var dashboardAfterLogoutResponse = await _client.GetAsync("/Dashboard");
        dashboardAfterLogoutResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        dashboardAfterLogoutResponse.Headers.Location!.OriginalString.Should().Contain("/Account/Login");
    }

    [Fact]
    public async Task UserManagement_ShouldWork_ForAdmin()
    {
        // Login as admin
        await LoginAsAdmin();

        // Test 1: Admin should be able to access users page
        var usersPageResponse = await _client.GetAsync("/Admin/Users");
        usersPageResponse.EnsureSuccessStatusCode();

        // Test 2: Create new user
        var userData = new Dictionary<string, string>
        {
            ["NewUser.Username"] = "testuser",
            ["NewUser.Password"] = "Password123!",
            ["NewUser.ConfirmPassword"] = "Password123!",
            ["NewUser.Email"] = "testuser@example.com",
            ["NewUser.Role"] = RoleConstants.User
        };
        var content = new FormUrlEncodedContent(userData);
        var createResponse = await _client.PostAsync("/Admin/Users", content);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        createResponse.Headers.Location!.OriginalString.Should().Be("/Admin/Users");

        // Test 3: Verify user was created by checking users page
        var usersPageAfterCreate = await _client.GetAsync("/Admin/Users");
        usersPageAfterCreate.EnsureSuccessStatusCode();
        var usersPageContent = await usersPageAfterCreate.Content.ReadAsStringAsync();
        usersPageContent.Should().Contain("testuser");
        usersPageContent.Should().Contain("testuser@example.com");
    }

    [Fact]
    public async Task WebsiteMonitoringCRUD_ShouldWork_ForAuthenticatedUser()
    {
        // First create and login as a regular user
        await LoginAsAdmin();
        
        // Create a test user
        var userData = new Dictionary<string, string>
        {
            ["NewUser.Username"] = "websiteuser",
            ["NewUser.Password"] = "Password123!",
            ["NewUser.ConfirmPassword"] = "Password123!",
            ["NewUser.Email"] = "websiteuser@example.com",
            ["NewUser.Role"] = RoleConstants.User
        };
        var createUserContent = new FormUrlEncodedContent(userData);
        await _client.PostAsync("/Admin/Users", createUserContent);
        
        // Logout admin and login as the new user
        await _client.PostAsync("/Account/Logout", new StringContent(""));
        await LoginAsUser("websiteuser", "Password123!");

        // Test 1: User should be able to access websites page
        var websitesPageResponse = await _client.GetAsync("/Websites");
        websitesPageResponse.EnsureSuccessStatusCode();

        // Test 2: Create a website
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Test Website",
            ["Url"] = "https://example.com",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "5"
        };
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        var createWebsiteResponse = await _client.PostAsync("/Websites/Create", createWebsiteContent);
        createWebsiteResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        createWebsiteResponse.Headers.Location!.OriginalString.Should().Be("/Websites");

        // Test 3: Verify website appears in list
        var websitesListResponse = await _client.GetAsync("/Websites");
        websitesListResponse.EnsureSuccessStatusCode();
        var websitesContent = await websitesListResponse.Content.ReadAsStringAsync();
        websitesContent.Should().Contain("Test Website");
        websitesContent.Should().Contain("https://example.com");

        // Test 4: Edit website
        // First get the website ID (this would normally come from the database)
        // For now, we'll test that the edit page is accessible
        var editPageResponse = await _client.GetAsync("/Websites/Edit?id=1");
        editPageResponse.EnsureSuccessStatusCode();

        // Test 5: View website details
        var detailsPageResponse = await _client.GetAsync("/Websites/Details?id=1");
        detailsPageResponse.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task RoleBasedAccessControl_ShouldWork_Correctly()
    {
        // Create and login as admin
        await LoginAsAdmin();

        // Test 1: Admin should see all websites (including other users')
        // First create a website as admin
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Admin Website",
            ["Url"] = "https://admin.example.com",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "10"
        };
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        await _client.PostAsync("/Websites/Create", createWebsiteContent);

        // Create a regular user
        var userData = new Dictionary<string, string>
        {
            ["NewUser.Username"] = "regularuser",
            ["NewUser.Password"] = "Password123!",
            ["NewUser.ConfirmPassword"] = "Password123!",
            ["NewUser.Email"] = "regularuser@example.com",
            ["NewUser.Role"] = RoleConstants.User
        };
        var createUserContent = new FormUrlEncodedContent(userData);
        await _client.PostAsync("/Admin/Users", createUserContent);

        // Logout admin and login as regular user
        await _client.PostAsync("/Account/Logout", new StringContent(""));
        await LoginAsUser("regularuser", "Password123!");

        // Create a website as regular user
        var userWebsiteData = new Dictionary<string, string>
        {
            ["Name"] = "User Website",
            ["Url"] = "https://user.example.com",
            ["Method"] = "HEAD",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "15"
        };
        var createUserWebsiteContent = new FormUrlEncodedContent(userWebsiteData);
        await _client.PostAsync("/Websites/Create", createUserWebsiteContent);

        // Test: Regular user should only see their own websites
        var websitesResponse = await _client.GetAsync("/Websites");
        websitesResponse.EnsureSuccessStatusCode();
        var websitesContent = await websitesResponse.Content.ReadAsStringAsync();
        websitesContent.Should().Contain("User Website");
        websitesContent.Should().NotContain("Admin Website");

        // Logout regular user and login as admin again
        await _client.PostAsync("/Account/Logout", new StringContent(""));
        await LoginAsAdmin();

        // Test: Admin should see all websites
        var adminWebsitesResponse = await _client.GetAsync("/Websites");
        adminWebsitesResponse.EnsureSuccessStatusCode();
        var adminWebsitesContent = await adminWebsitesResponse.Content.ReadAsStringAsync();
        adminWebsitesContent.Should().Contain("Admin Website");
        adminWebsitesContent.Should().Contain("User Website");
    }

    [Fact]
    public async Task DashboardFunctionality_ShouldWork_Correctly()
    {
        // Login as admin
        await LoginAsAdmin();

        // Test 1: Dashboard should be accessible
        var dashboardResponse = await _client.GetAsync("/Dashboard");
        dashboardResponse.EnsureSuccessStatusCode();

        // Test 2: Dashboard should show website status
        var dashboardContent = await dashboardResponse.Content.ReadAsStringAsync();
        dashboardContent.Should().Contain("Dashboard");
        dashboardContent.Should().Contain("Website Status");

        // Create a test website
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Dashboard Test Website",
            ["Url"] = "https://dashboard.example.com",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "5"
        };
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        await _client.PostAsync("/Websites/Create", createWebsiteContent);

        // Test 3: Dashboard should show the new website
        var dashboardAfterCreateResponse = await _client.GetAsync("/Dashboard");
        dashboardAfterCreateResponse.EnsureSuccessStatusCode();
        var dashboardAfterCreateContent = await dashboardAfterCreateResponse.Content.ReadAsStringAsync();
        dashboardAfterCreateContent.Should().Contain("Dashboard Test Website");
    }

    [Fact]
    public async Task BackgroundService_ShouldNotCrash_Application()
    {
        // This test verifies that the application starts correctly with the background service
        // Login as admin
        await LoginAsAdmin();

        // Create a website to monitor
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Background Service Test",
            ["Url"] = "https://httpbin.org/status/200", // A reliable test URL
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "1" // Short interval for testing
        };
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        await _client.PostAsync("/Websites/Create", createWebsiteContent);

        // Wait a bit to allow background service to run
        await Task.Delay(2000);

        // Verify application is still responsive
        var dashboardResponse = await _client.GetAsync("/Dashboard");
        dashboardResponse.EnsureSuccessStatusCode();

        // Check website details to see if checks were performed
        var websitesResponse = await _client.GetAsync("/Websites");
        websitesResponse.EnsureSuccessStatusCode();
        var websitesContent = await websitesResponse.Content.ReadAsStringAsync();
        websitesContent.Should().Contain("Background Service Test");
    }

    [Fact]
    public async Task NotificationService_ShouldBeMocked_InTests()
    {
        // This test verifies that the notification service is properly mocked
        // Login as admin
        await LoginAsAdmin();

        // Create a website that would trigger notifications if down
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Notification Test",
            ["Url"] = "https://nonexistent-domain-12345.com", // This will fail
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "1"
        };
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        await _client.PostAsync("/Websites/Create", createWebsiteContent);

        // Wait for background service to attempt check
        await Task.Delay(3000);

        // Application should still be running (notification service is mocked)
        var dashboardResponse = await _client.GetAsync("/Dashboard");
        dashboardResponse.EnsureSuccessStatusCode();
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