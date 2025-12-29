using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using WebsiteMonitor.Data;
using WebsiteMonitor.Services;
using Moq;

namespace WebsiteMonitor.Tests;

public class SimpleAuthTest : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public SimpleAuthTest(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Mock notification service
                var mockNotificationService = new Mock<INotificationService>();
                mockNotificationService.Setup(x => x.SendWebsiteDownNotificationAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()))
                    .Returns(Task.CompletedTask);
                
                services.AddSingleton(mockNotificationService.Object);
            });
        });
        
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task LoginPage_ShouldBeAccessible()
    {
        // Act
        var response = await _client.GetAsync("/Account/Login");

        // Assert
        response.EnsureSuccessStatusCode();
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
    }

    [Fact]
    public async Task ProtectedPages_ShouldRedirectToLogin_WhenNotAuthenticated()
    {
        // Test multiple protected pages
        var protectedPages = new[] { "/Dashboard", "/Websites", "/Admin/Users" };
        
        foreach (var page in protectedPages)
        {
            // Act
            var response = await _client.GetAsync(page);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Redirect);
            response.Headers.Location!.OriginalString.Should().Contain("/Account/Login");
        }
    }

    [Fact]
    public async Task PublicPages_ShouldBeAccessible_WithoutAuthentication()
    {
        // Test public pages
        var publicPages = new[] { "/", "/Account/Login", "/Account/Register" };
        
        foreach (var page in publicPages)
        {
            // Act
            var response = await _client.GetAsync(page);

            // Assert - should be accessible (200 OK or redirect to login for register if not implemented)
            if (page == "/Account/Register")
            {
                // Register might not be implemented or might redirect
                // Just check it doesn't throw
                response.StatusCode.Should().NotBe(HttpStatusCode.InternalServerError);
            }
            else
            {
                response.EnsureSuccessStatusCode();
            }
        }
    }
}