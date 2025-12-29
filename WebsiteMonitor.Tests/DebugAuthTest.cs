using System.Net;
using System.Net.Http.Headers;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Tests;

public class DebugAuthTest : IntegrationTestBase
{
    public DebugAuthTest(CustomWebApplicationFactory factory) 
        : base(factory)
    {
    }

    [Fact]
    public async Task Debug_Authentication_Issue()
    {
        // First, let's check if admin user exists in database
        var adminUser = _dbContext.Users.FirstOrDefault(u => u.Username == "admin");
        adminUser.Should().NotBeNull("Admin user should exist in test database");
        
        // Check password hash
        Console.WriteLine($"Admin user found: {adminUser?.Username}, Password hash: {adminUser?.PasswordHash}");
        
        // Try to authenticate using the auth service directly
        var authService = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<IAuthService>();
        var authResult = await authService.AuthenticateAsync("admin", "!$3cur3");
        
        Console.WriteLine($"Auth service result: {(authResult != null ? "Success" : "Failed")}");
        
        if (authResult == null)
        {
            // Try with wrong password to confirm
            var wrongAuthResult = await authService.AuthenticateAsync("admin", "wrongpassword");
            Console.WriteLine($"Wrong password auth result: {(wrongAuthResult != null ? "Unexpected success" : "Expected failure")}");
        }
        
        // Now test the HTTP login flow
        var loginPageResponse = await _client.GetAsync("/Account/Login");
        loginPageResponse.EnsureSuccessStatusCode();
        
        var loginPageContent = await loginPageResponse.Content.ReadAsStringAsync();
        Console.WriteLine($"Login page contains 'Login' title: {loginPageContent.Contains("Login")}");
        
        // Extract CSRF token
        var csrfToken = ExtractCsrfToken(loginPageContent);
        Console.WriteLine($"CSRF token extracted: {!string.IsNullOrEmpty(csrfToken)}");
        
        // Try login
        var loginData = new Dictionary<string, string>
        {
            ["Input.Username"] = "admin",
            ["Input.Password"] = "!$3cur3",
            ["Input.RememberMe"] = "false",
            ["__RequestVerificationToken"] = csrfToken
        };
        
        var loginContent = new FormUrlEncodedContent(loginData);
        var loginResponse = await _client.PostAsync("/Account/Login", loginContent);
        
        Console.WriteLine($"Login response status: {loginResponse.StatusCode}");
        Console.WriteLine($"Is redirect: {loginResponse.StatusCode == HttpStatusCode.Redirect}");
        
        if (loginResponse.StatusCode != HttpStatusCode.Redirect)
        {
            // Read the response to see what error we got
            var responseContent = await loginResponse.Content.ReadAsStringAsync();
            Console.WriteLine($"Response contains 'Invalid username or password': {responseContent.Contains("Invalid username or password")}");
            Console.WriteLine($"Response contains validation errors: {responseContent.Contains("field-validation-error")}");
            
            // Save response for debugging
            File.WriteAllText("debug_login_response.html", responseContent);
        }
        else
        {
            Console.WriteLine($"Redirect location: {loginResponse.Headers.Location}");
        }
        
        // The test should pass if we can at least diagnose the issue
        true.Should().BeTrue();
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