using System.Net;
using FluentAssertions;

namespace WebsiteMonitor.Tests;

public class AuthFilterTest : IntegrationTestBase
{
    public AuthFilterTest(CustomWebApplicationFactory factory) 
        : base(factory)
    {
    }

    [Fact]
    public async Task GlobalAuthorizationFilter_Should_Redirect_Unauthenticated_Users()
    {
        // Test that protected pages redirect to login
        var protectedPages = new[] 
        { 
            "/Dashboard", 
            "/Websites", 
            "/Admin/Users" 
        };
        
        foreach (var page in protectedPages)
        {
            var response = await _client.GetAsync(page);
            response.StatusCode.Should().Be(HttpStatusCode.Redirect, 
                $"Page {page} should redirect unauthenticated users");
            
            if (response.StatusCode == HttpStatusCode.Redirect)
            {
                response.Headers.Location!.OriginalString.Should().Contain("/Account/Login",
                    $"Page {page} should redirect to login page");
            }
        }
        
        // Test that whitelisted pages are accessible
        var whitelistedPages = new[] 
        { 
            "/Account/Login", 
            "/Error" 
        };
        
        foreach (var page in whitelistedPages)
        {
            var response = await _client.GetAsync(page);
            response.StatusCode.Should().Be(HttpStatusCode.OK,
                $"Whitelisted page {page} should be accessible without authentication");
        }
    }
    
    [Fact]
    public async Task Login_Should_Work_With_Correct_Credentials()
    {
        // Get login page and extract CSRF token
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        loginPageResponse.EnsureSuccessStatusCode();
        
        var loginPageContent = await loginPageResponse.Content.ReadAsStringAsync();
        var csrfToken = ExtractCsrfToken(loginPageContent);
        
        // Submit login form
        var loginData = new Dictionary<string, string>
        {
            ["Input.Username"] = "admin",
            ["Input.Password"] = "!$3cur3",
            ["Input.RememberMe"] = "false",
            ["__RequestVerificationToken"] = csrfToken
        };
        
        var loginContent = new FormUrlEncodedContent(loginData);
        var loginResponse = await _client.PostAsync("/Account/Login", loginContent);
        
        // Check if login was successful
        loginResponse.StatusCode.Should().Be(HttpStatusCode.Redirect,
            "Login with correct credentials should redirect");
        
        if (loginResponse.StatusCode == HttpStatusCode.Redirect)
        {
            // Follow the redirect
            var redirectedResponse = await _client.GetAsync(loginResponse.Headers.Location!);
            redirectedResponse.StatusCode.Should().Be(HttpStatusCode.OK,
                "Should be able to access page after login");
        }
        else
        {
            // Login failed, check why
            var responseContent = await loginResponse.Content.ReadAsStringAsync();
            responseContent.Should().NotContain("Invalid username or password",
                "Login should not fail with correct credentials");
        }
    }
    
    private string ExtractCsrfToken(string htmlContent)
    {
        var tokenStart = htmlContent.IndexOf("__RequestVerificationToken");
        if (tokenStart == -1) return string.Empty;
        
        var valueStart = htmlContent.IndexOf("value=\"", tokenStart) + 7;
        var valueEnd = htmlContent.IndexOf("\"", valueStart);
        return htmlContent.Substring(valueStart, valueEnd - valueStart);
    }
}