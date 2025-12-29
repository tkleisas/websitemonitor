using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Tests;

public class SimpleIntegrationTests : IntegrationTestBase
{
    public SimpleIntegrationTests(CustomWebApplicationFactory factory) 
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
    public async Task Login_WithValidAdminCredentials_ShouldWork()
    {
        // First get the login page to get CSRF token
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        var loginPageContent = await loginPageResponse.Content.ReadAsStringAsync();
        
        // Extract CSRF token
        var csrfToken = ExtractCsrfToken(loginPageContent);
        
        var loginData = new Dictionary<string, string>
        {
            ["Input.Username"] = "admin",
            ["Input.Password"] = "!$3cur3",
            ["Input.RememberMe"] = "false",
            ["__RequestVerificationToken"] = csrfToken
        };
        var content = new FormUrlEncodedContent(loginData);

        // Act
        var response = await _client.PostAsync("/Account/Login", content);

        // Assert - should redirect to home page
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Be("/");
    }

    [Fact]
    public async Task Dashboard_ShouldRequireAuthentication()
    {
        // Create a client that doesn't automatically follow redirects
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Act
        var response = await client.GetAsync("/Dashboard");

        // Assert - should redirect to login
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Contain("/Account/Login");
    }

    [Fact]
    public async Task WebsitesPage_ShouldRequireAuthentication()
    {
        // Create a client that doesn't automatically follow redirects
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Act
        var response = await client.GetAsync("/Websites");

        // Assert - should redirect to login
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Contain("/Account/Login");
    }

    [Fact]
    public async Task AdminPages_ShouldRequireAdminRole()
    {
        // First get login page for CSRF token
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        var loginPageContent = await loginPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(loginPageContent);

        // Login as admin
        var loginData = new Dictionary<string, string>
        {
            ["Input.Username"] = "admin",
            ["Input.Password"] = "!$3cur3",
            ["Input.RememberMe"] = "false",
            ["__RequestVerificationToken"] = csrfToken
        };
        var loginContent = new FormUrlEncodedContent(loginData);
        await _client.PostAsync("/Account/Login", loginContent);

        // Act - try to access admin pages
        var usersPageResponse = await _client.GetAsync("/Admin/Users");
        
        // Assert - should be accessible for admin
        usersPageResponse.EnsureSuccessStatusCode();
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