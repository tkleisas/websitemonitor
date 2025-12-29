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

public class IntegrationTestSuite : IntegrationTestBase
{
    public IntegrationTestSuite(CustomWebApplicationFactory factory) 
        : base(factory)
    {
    }

    [Fact]
    public async Task Test_Authentication_Flow_Complete()
    {
        // Test 1: Login page accessible without authentication
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        loginPageResponse.EnsureSuccessStatusCode();
        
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
        
        // Test 3: Dashboard accessible after login
        var dashboardResponse = await _client.GetAsync("/Dashboard");
        dashboardResponse.EnsureSuccessStatusCode();
        
        // Test 4: Logout
        var logoutResponse = await _client.PostAsync("/Account/Login?handler=Logout", new StringContent(""));
        logoutResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        logoutResponse.Headers.Location!.OriginalString.Should().Contain("/Account/Login");
        
        // Test 5: Dashboard requires authentication again
        var dashboardAfterLogoutResponse = await _client.GetAsync("/Dashboard");
        dashboardAfterLogoutResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        dashboardAfterLogoutResponse.Headers.Location!.OriginalString.Should().Contain("/Account/Login");
    }

    [Fact]
    public async Task Test_User_Management_Admin_Only()
    {
        // Login as admin first
        await LoginAsAdmin();
        
        // Test 1: Admin can access users page
        var usersPageResponse = await _client.GetAsync("/Admin/Users");
        usersPageResponse.EnsureSuccessStatusCode();
        
        // Test 2: Create new user
        var usersPageContent = await usersPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(usersPageContent);
        
        var userData = new Dictionary<string, string>
        {
            ["NewUser.Username"] = "testuser_" + Guid.NewGuid().ToString()[..8],
            ["NewUser.Password"] = "Password123!",
            ["NewUser.ConfirmPassword"] = "Password123!",
            ["NewUser.Email"] = $"testuser_{Guid.NewGuid().ToString()[..8]}@example.com",
            ["NewUser.Role"] = RoleConstants.User,
            ["__RequestVerificationToken"] = csrfToken
        };
        
        var createUserContent = new FormUrlEncodedContent(userData);
        var createResponse = await _client.PostAsync("/Admin/Users", createUserContent);
        
        // Should redirect back to users page
        createResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        createResponse.Headers.Location!.OriginalString.Should().Be("/Admin/Users");
        
        // Test 3: Verify user appears in list
        var usersListResponse = await _client.GetAsync("/Admin/Users");
        usersListResponse.EnsureSuccessStatusCode();
        var usersListContent = await usersListResponse.Content.ReadAsStringAsync();
        usersListContent.Should().Contain(userData["NewUser.Username"]);
    }

    [Fact]
    public async Task Test_Website_Monitoring_CRUD()
    {
        // Create and login as a test user
        var username = "websiteuser_" + Guid.NewGuid().ToString()[..8];
        var password = "Password123!";
        
        await CreateAndLoginTestUser(username, password);
        
        // Test 1: Websites page accessible
        var websitesPageResponse = await _client.GetAsync("/Websites");
        websitesPageResponse.EnsureSuccessStatusCode();
        
        // Test 2: Create website
        var websitesPageContent = await websitesPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(websitesPageContent);
        
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Test Website " + Guid.NewGuid().ToString()[..8],
            ["Url"] = "https://example.com",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "5",
            ["__RequestVerificationToken"] = csrfToken
        };
        
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        var createResponse = await _client.PostAsync("/Websites/Create", createWebsiteContent);
        
        // Should redirect to websites list
        createResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        createResponse.Headers.Location!.OriginalString.Should().Be("/Websites");
        
        // Test 3: Verify website appears in list
        var websitesListResponse = await _client.GetAsync("/Websites");
        websitesListResponse.EnsureSuccessStatusCode();
        var websitesListContent = await websitesListResponse.Content.ReadAsStringAsync();
        websitesListContent.Should().Contain(websiteData["Name"]);
    }

    [Fact]
    public async Task Test_Role_Based_Access_Control()
    {
        // Create admin and regular user
        var adminUsername = "admin_test_" + Guid.NewGuid().ToString()[..8];
        var userUsername = "user_test_" + Guid.NewGuid().ToString()[..8];
        var password = "Password123!";
        
        // First login as admin to create users
        await LoginAsAdmin();
        
        // Create admin user
        await CreateUser(adminUsername, password, RoleConstants.Admin);
        
        // Create regular user
        await CreateUser(userUsername, password, RoleConstants.User);
        
        // Logout admin
        await _client.PostAsync("/Account/Login?handler=Logout", new StringContent(""));
        
        // Login as regular user
        await LoginAsUser(userUsername, password);
        
        // Create website as regular user
        var websitesPageResponse = await _client.GetAsync("/Websites");
        websitesPageResponse.EnsureSuccessStatusCode();
        var websitesPageContent = await websitesPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(websitesPageContent);
        
        var userWebsiteData = new Dictionary<string, string>
        {
            ["Name"] = "User Website " + Guid.NewGuid().ToString()[..8],
            ["Url"] = "https://user.example.com",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "10",
            ["__RequestVerificationToken"] = csrfToken
        };
        
        var createUserWebsiteContent = new FormUrlEncodedContent(userWebsiteData);
        await _client.PostAsync("/Websites/Create", createUserWebsiteContent);
        
        // Logout regular user and login as admin
        await _client.PostAsync("/Account/Login?handler=Logout", new StringContent(""));
        await LoginAsUser(adminUsername, password);
        
        // Admin should see all websites
        var adminWebsitesResponse = await _client.GetAsync("/Websites");
        adminWebsitesResponse.EnsureSuccessStatusCode();
        var adminWebsitesContent = await adminWebsitesResponse.Content.ReadAsStringAsync();
        
        // Admin dashboard should show stats
        var dashboardResponse = await _client.GetAsync("/Dashboard");
        dashboardResponse.EnsureSuccessStatusCode();
        var dashboardContent = await dashboardResponse.Content.ReadAsStringAsync();
        dashboardContent.Should().Contain("Dashboard");
    }

    [Fact]
    public async Task Test_Background_Service_Integration()
    {
        // Login as admin
        await LoginAsAdmin();
        
        // Create a test website
        var websitesPageResponse = await _client.GetAsync("/Websites");
        websitesPageResponse.EnsureSuccessStatusCode();
        var websitesPageContent = await websitesPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(websitesPageContent);
        
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Background Test " + Guid.NewGuid().ToString()[..8],
            ["Url"] = "https://httpbin.org/status/200", // Reliable test URL
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "1",
            ["__RequestVerificationToken"] = csrfToken
        };
        
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        await _client.PostAsync("/Websites/Create", createWebsiteContent);
        
        // Wait a bit for background service to potentially run
        await Task.Delay(2000);
        
        // Application should still be responsive
        var dashboardResponse = await _client.GetAsync("/Dashboard");
        dashboardResponse.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Test_Notification_Service_Mocking()
    {
        // Login as admin
        await LoginAsAdmin();
        
        // Create a website that would fail (non-existent domain)
        var websitesPageResponse = await _client.GetAsync("/Websites");
        websitesPageResponse.EnsureSuccessStatusCode();
        var websitesPageContent = await websitesPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(websitesPageContent);
        
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = "Notification Test " + Guid.NewGuid().ToString()[..8],
            ["Url"] = "https://nonexistent-domain-" + Guid.NewGuid().ToString()[..8] + ".com",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "1",
            ["__RequestVerificationToken"] = csrfToken
        };
        
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        await _client.PostAsync("/Websites/Create", createWebsiteContent);
        
        // Wait for background service
        await Task.Delay(3000);
        
        // Application should still work (notification service is mocked)
        var dashboardResponse = await _client.GetAsync("/Dashboard");
        dashboardResponse.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Test_Dashboard_Functionality()
    {
        // Login as admin
        await LoginAsAdmin();
        
        // Dashboard should be accessible
        var dashboardResponse = await _client.GetAsync("/Dashboard");
        dashboardResponse.EnsureSuccessStatusCode();
        
        var dashboardContent = await dashboardResponse.Content.ReadAsStringAsync();
        dashboardContent.Should().Contain("Dashboard");
        
        // Create a test website
        var websitesPageResponse = await _client.GetAsync("/Websites");
        websitesPageResponse.EnsureSuccessStatusCode();
        var websitesPageContent = await websitesPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(websitesPageContent);
        
        var websiteName = "Dashboard Test " + Guid.NewGuid().ToString()[..8];
        var websiteData = new Dictionary<string, string>
        {
            ["Name"] = websiteName,
            ["Url"] = "https://dashboard.example.com",
            ["Method"] = "GET",
            ["Headers"] = "{}",
            ["CheckIntervalMinutes"] = "5",
            ["__RequestVerificationToken"] = csrfToken
        };
        
        var createWebsiteContent = new FormUrlEncodedContent(websiteData);
        await _client.PostAsync("/Websites/Create", createWebsiteContent);
        
        // Dashboard should show the website
        var dashboardAfterCreateResponse = await _client.GetAsync("/Dashboard");
        dashboardAfterCreateResponse.EnsureSuccessStatusCode();
        var dashboardAfterCreateContent = await dashboardAfterCreateResponse.Content.ReadAsStringAsync();
        dashboardAfterCreateContent.Should().Contain(websiteName);
    }

    [Fact]
    public async Task Test_Security_Features()
    {
        // Test 1: Protected pages redirect to login
        var protectedPages = new[] { "/Dashboard", "/Websites", "/Admin/Users" };
        
        foreach (var page in protectedPages)
        {
            var response = await _client.GetAsync(page);
            response.StatusCode.Should().Be(HttpStatusCode.Redirect);
            response.Headers.Location!.OriginalString.Should().Contain("/Account/Login");
        }
        
        // Test 2: Login with invalid credentials
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        loginPageResponse.EnsureSuccessStatusCode();
        var loginPageContent = await loginPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(loginPageContent);
        
        var invalidLoginData = new Dictionary<string, string>
        {
            ["Input.Username"] = "nonexistent",
            ["Input.Password"] = "wrongpassword",
            ["Input.RememberMe"] = "false",
            ["__RequestVerificationToken"] = csrfToken
        };
        
        var invalidLoginContent = new FormUrlEncodedContent(invalidLoginData);
        var invalidLoginResponse = await _client.PostAsync("/Account/Login", invalidLoginContent);
        
        // Should stay on login page with error
        invalidLoginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var invalidLoginResponseContent = await invalidLoginResponse.Content.ReadAsStringAsync();
        invalidLoginResponseContent.Should().Contain("Invalid username or password");
    }

    private async Task LoginAsAdmin()
    {
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        loginPageResponse.EnsureSuccessStatusCode();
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
        loginPageResponse.EnsureSuccessStatusCode();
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

    private async Task CreateUser(string username, string password, string role)
    {
        var usersPageResponse = await _client.GetAsync("/Admin/Users");
        usersPageResponse.EnsureSuccessStatusCode();
        var usersPageContent = await usersPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(usersPageContent);
        
        var userData = new Dictionary<string, string>
        {
            ["NewUser.Username"] = username,
            ["NewUser.Password"] = password,
            ["NewUser.ConfirmPassword"] = password,
            ["NewUser.Email"] = $"{username}@example.com",
            ["NewUser.Role"] = role,
            ["__RequestVerificationToken"] = csrfToken
        };
        
        var createUserContent = new FormUrlEncodedContent(userData);
        await _client.PostAsync("/Admin/Users", createUserContent);
    }

    private async Task CreateAndLoginTestUser(string username, string password)
    {
        // First login as admin to create user
        await LoginAsAdmin();
        
        // Create the test user
        await CreateUser(username, password, RoleConstants.User);
        
        // Logout admin
        await _client.PostAsync("/Account/Login?handler=Logout", new StringContent(""));
        
        // Login as the test user
        await LoginAsUser(username, password);
    }

    private string ExtractCsrfToken(string htmlContent)
    {
        // Look for CSRF token in form
        var tokenStart = htmlContent.IndexOf("__RequestVerificationToken");
        if (tokenStart == -1)
        {
            // Try meta tag
            tokenStart = htmlContent.IndexOf("csrf-token");
            if (tokenStart != -1)
            {
                var contentStart = htmlContent.IndexOf("content=\"", tokenStart) + 9;
                var contentEnd = htmlContent.IndexOf("\"", contentStart);
                return htmlContent.Substring(contentStart, contentEnd - contentStart);
            }
            return string.Empty;
        }
        
        var valueStart = htmlContent.IndexOf("value=\"", tokenStart) + 7;
        var valueEnd = htmlContent.IndexOf("\"", valueStart);
        return htmlContent.Substring(valueStart, valueEnd - valueStart);
    }
}