using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using WebsiteMonitor.Data;
using WebsiteMonitor.Services;
using WebsiteMonitor.Filters;
using Moq;

namespace WebsiteMonitor.Tests;

public class TestStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Add services to the container.
        services.AddRazorPages();

        // Add in-memory database for testing
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseInMemoryDatabase("TestDatabase");
        });

        // Register services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IWebsiteService, WebsiteService>();
        services.AddScoped<IAuthorizationService, AuthorizationService>();
        services.AddScoped<IHttpCheckerService, HttpCheckerService>();
        services.AddScoped<PasswordHasher>();
        services.AddScoped<IPasswordValidator, PasswordValidator>();

        // Mock notification service to prevent actual email sending
        var mockNotificationService = new Mock<INotificationService>();
        mockNotificationService.Setup(x => x.SendWebsiteDownNotificationAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        
        services.AddSingleton(mockNotificationService.Object);

        // Add background monitoring service
        services.AddHostedService<WebsiteMonitoringService>();

        // Add HTTP client for website checks
        services.AddHttpClient("WebsiteChecker")
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            });

        // Configure authentication cookie
        services.AddAuthentication("CookieAuth")
            .AddCookie("CookieAuth", options =>
            {
                options.Cookie.Name = configuration["AppSettings:CookieName"] ?? "WebsiteMonitor.Test.Auth";
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(
                    int.Parse(configuration["AppSettings:SessionTimeoutMinutes"] ?? "30"));
                
                // Security settings for the authentication cookie
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
                options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
            });

        // Add authorization
        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
            options.AddPolicy("UserOnly", policy => policy.RequireRole("User", "Admin"));
        });

        // Add global filters - IMPORTANT: These must be enabled for tests to work correctly
        services.AddMvc(options =>
        {
            options.Filters.Add<GlobalAuthorizationFilter>();
            options.Filters.Add<AutoValidateAntiforgeryTokenAttribute>();
        });
    }
}