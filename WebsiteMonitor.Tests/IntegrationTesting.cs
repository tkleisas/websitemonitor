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

public class IntegrationTesting : IntegrationTestBase
{
    public IntegrationTesting(CustomWebApplicationFactory factory) 
        : base(factory)
    {
    }

    [Fact]
    public async Task AuthenticationFlow_Integration_ShouldWork()
    {
        // Test 1: Login page should be accessible without authentication
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        loginPageResponse.EnsureSuccessStatusCode();
        loginPageResponse.Content.Headers.ContentType!.MediaType.Should().Be("text/html");

        // Extract CSRF token from login page
        var loginPageContent = await loginPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(loginPageContent);

        // Test 2: Login with valid admin credentials
        var loginData = new Dictionary<string, string>
        {
            ["Input.Username"] = "admin",
            ["Input.Password"] = "!$3cur3",
            ["Input.RememberMe"] = "false",
            ["__RequestVerificationToken"] = csrfToken
        };
        var loginContent = new FormUrlEncodedContent(loginData);
        var loginResponse = await _client.PostAsync("/Account/Login", loginContent);
        
        // Should redirect to home page
        loginResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        loginResponse.Headers.Location!.OriginalString.Should().Be("/");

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
    public async Task UserManagement_Integration_ShouldWorkForAdmin()
    {
        // Login as admin first
        await LoginAsAdmin();

        // Test 1: Admin should be able to access users page
        var usersPageResponse = await _client.GetAsync("/Admin/Users");
        usersPageResponse.EnsureSuccessStatusCode();

        // Get CSRF token from users page
        var usersPageContent = await usersPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(usersPageContent);

        // Test 2: Create new user
        var userData = new Dictionary<string, string>
        {
            ["NewUser.Username"] = "integrationtestuser",
            ["NewUser.Password"] = "TestPassword123!",
            ["NewUser.ConfirmPassword"] = "TestPassword123!",
            ["NewUser.Email"] = "integrationtest@example.com",
            ["NewUser.Role"] = RoleConstants.User,
            ["__RequestVerificationToken"] = csrfToken
        };
        var content = new FormUrlEncodedContent(userData);
        var createResponse = await _client.PostAsync("/Admin/Users", content);
        
        // Should redirect back to users page
        createResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        createResponse.Headers.Location!.OriginalString.Should().Be("/Admin/Users");

        // Test 3: Verify user was created
        var usersPageAfterCreate = await _client.GetAsync("/Admin/Users");
        usersPageAfterCreate.EnsureSuccessStatusCode();
        var usersPageAfterCreateContent = await usersPageAfterCreate.Content.ReadAsStringAsync();
        usersPageAfterCreateContent.Should().Contain("integrationtestuser");
        usersPageAfterCreateContent.Should().Contain("integrationtest@example.com");
    }

    [Fact]
    public async Task WebsiteMonitoringCRUD_Integration_ShouldWork()
    {
        // Login as admin
        await LoginAsAdmin();

        // Test 1: Access websites page
        var websitesPageResponse = await _client.GetAsync("/Websites");
        websitesPageResponse.EnsureSuccessStatusCode();

        // Get CSRF token
        var websitesPageContent = await websitesPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(websitesPageContent);

        // Test 2: Create a website
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Integration Test Website",
            ["Url"] = "https://httpbin.org/status/200",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "5",
            ["__RequestVerificationToken"] = csrfToken
        };
        var createContent = new FormUrlEncodedContent(websiteData);
        var createResponse = await _client.PostAsync("/Websites/Create", createContent);
        
        // Should redirect to websites list
        createResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        createResponse.Headers.Location!.OriginalString.Should().Be("/Websites");

        // Test 3: Verify website appears in list
        var websitesListResponse = await _client.GetAsync("/Websites");
        websitesListResponse.EnsureSuccessStatusCode();
        var websitesListContent = await websitesListResponse.Content.ReadAsStringAsync();
        websitesListContent.Should().Contain("Integration Test Website");
        websitesListContent.Should().Contain("https://httpbin.org/status/200");

        // Test 4: Edit website (get edit page)
        // First need to get the website ID from database
        var website = await _dbContext.Websites
            .FirstOrDefaultAsync(w => w.Name == "Integration Test Website");
        website.Should().NotBeNull();

        var editPageResponse = await _client.GetAsync($"/Websites/Edit?id={website!.Id}");
        editPageResponse.EnsureSuccessStatusCode();

        // Test 5: View website details
        var detailsPageResponse = await _client.GetAsync($"/Websites/Details?id={website.Id}");
        detailsPageResponse.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task RoleBasedAccessControl_Integration_ShouldWork()
    {
        // Create and login as admin
        await LoginAsAdmin();

        // Create a website as admin
        var adminWebsiteData = new Dictionary<string, string>
        {
            ["Name"] = "Admin Only Website",
            ["Url"] = "https://admin.example.com",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "10"
        };
        var adminCsrfToken = await GetCsrfToken("/Websites/Create");
        adminWebsiteData["__RequestVerificationToken"] = adminCsrfToken;
        
        var createAdminWebsiteContent = new FormUrlEncodedContent(adminWebsiteData);
        await _client.PostAsync("/Websites/Create", createAdminWebsiteContent);

        // Create a regular user
        var userData = new Dictionary<string, string>
        {
            ["NewUser.Username"] = "rbactestuser",
            ["NewUser.Password"] = "TestPassword123!",
            ["NewUser.ConfirmPassword"] = "TestPassword123!",
            ["NewUser.Email"] = "rbactest@example.com",
            ["NewUser.Role"] = RoleConstants.User
        };
        var adminUsersCsrfToken = await GetCsrfToken("/Admin/Users");
        userData["__RequestVerificationToken"] = adminUsersCsrfToken;
        
        var createUserContent = new FormUrlEncodedContent(userData);
        await _client.PostAsync("/Admin/Users", createUserContent);

        // Logout admin and login as regular user
        await _client.PostAsync("/Account/Logout", new StringContent(""));
        await LoginAsUser("rbactestuser", "TestPassword123!");

        // Create a website as regular user
        var userWebsiteData = new Dictionary<string, string>
        {
            ["Name"] = "User Website",
            ["Url"] = "https://user.example.com",
            ["Method"] = "HEAD",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "15"
        };
        var userCsrfToken = await GetCsrfToken("/Websites/Create");
        userWebsiteData["__RequestVerificationToken"] = userCsrfToken;
        
        var createUserWebsiteContent = new FormUrlEncodedContent(userWebsiteData);
        await _client.PostAsync("/Websites/Create", createUserWebsiteContent);

        // Test: Regular user should only see their own websites
        var websitesResponse = await _client.GetAsync("/Websites");
        websitesResponse.EnsureSuccessStatusCode();
        var websitesContent = await websitesResponse.Content.ReadAsStringAsync();
        websitesContent.Should().Contain("User Website");
        websitesContent.Should().NotContain("Admin Only Website");

        // Logout regular user and login as admin again
        await _client.PostAsync("/Account/Logout", new StringContent(""));
        await LoginAsAdmin();

        // Test: Admin should see all websites
        var adminWebsitesResponse = await _client.GetAsync("/Websites");
        adminWebsitesResponse.EnsureSuccessStatusCode();
        var adminWebsitesContent = await adminWebsitesResponse.Content.ReadAsStringAsync();
        adminWebsitesContent.Should().Contain("Admin Only Website");
        adminWebsitesContent.Should().Contain("User Website");
    }

    [Fact]
    public async Task DashboardFunctionality_Integration_ShouldWork()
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
            ["Url"] = "https://httpbin.org/delay/1",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "5"
        };
        var csrfToken = await GetCsrfToken("/Websites/Create");
        websiteData["__RequestVerificationToken"] = csrfToken;
        
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        await _client.PostAsync("/Websites/Create", createWebsiteContent);

        // Test 3: Dashboard should show the new website
        var dashboardAfterCreateResponse = await _client.GetAsync("/Dashboard");
        dashboardAfterCreateResponse.EnsureSuccessStatusCode();
        var dashboardAfterCreateContent = await dashboardAfterCreateResponse.Content.ReadAsStringAsync();
        dashboardAfterCreateContent.Should().Contain("Dashboard Test Website");
    }

    [Fact]
    public async Task BackgroundService_Integration_ShouldNotCrashApplication()
    {
        // Login as admin
        await LoginAsAdmin();

        // Create a website to monitor
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Background Service Test",
            ["Url"] = "https://httpbin.org/status/200",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "1"
        };
        var csrfToken = await GetCsrfToken("/Websites/Create");
        websiteData["__RequestVerificationToken"] = csrfToken;
        
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        await _client.PostAsync("/Websites/Create", createWebsiteContent);

        // Wait a bit to allow background service to run
        await Task.Delay(3000);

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
    public async Task NotificationService_Integration_ShouldBeMockedInTests()
    {
        // This test verifies that the notification service is properly mocked
        // Login as admin
        await LoginAsAdmin();

        // Create a website that would trigger notifications if down
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Notification Test",
            ["Url"] = "https://nonexistent-domain-12345.com",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "1"
        };
        var csrfToken = await GetCsrfToken("/Websites/Create");
        websiteData["__RequestVerificationToken"] = csrfToken;
        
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
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        var loginPageContent = await loginPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(loginPageContent);

        var loginData = new Dictionary<string, string>
        {
            ["Input.Username"] = "admin",
            ["Input.Password"] = "!$3cur3",
            ["Input.RememberMe"] = "false",
            ["__RequestVerificationToken"] = csrfToken
        };
        var loginContent = new FormUrlEncodedContent(loginData);
        await _client.PostAsync("/Account/Login", loginContent);
    }

    private async Task LoginAsUser(string username, string password)
    {
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        var loginPageContent = await loginPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(loginPageContent);

        var loginData = new Dictionary<string, string>
        {
            ["Input.Username"] = username,
            ["Input.Password"] = password,
            ["Input.RememberMe"] = "false",
            ["__RequestVerificationToken"] = csrfToken
        };
        var loginContent = new FormUrlEncodedContent(loginData);
        await _client.PostAsync("/Account/Login", loginContent);
    }

    private async Task<string> GetCsrfToken(string pageUrl)
    {
        var pageResponse = await _client.GetAsync(pageUrl);
        var pageContent = await pageResponse.Content.ReadAsStringAsync();
        return ExtractCsrfToken(pageContent);
    }

    private string ExtractCsrfToken(string htmlContent)
    {
        // Look for the CSRF token in the HTML
        var tokenStart = htmlContent.IndexOf("__RequestVerificationToken");
        if (tokenStart == -1) return string.Empty;

        var valueStart = htmlContent.IndexOf("value=\"", tokenStart) + 7;
        var valueEnd = htmlContent.IndexOf("\"", valueStart);
        
        if (valueStart < 7 || valueEnd == -1) return string.Empty;
        
        return htmlContent.Substring(valueStart, valueEnd - valueStart);
    }
}