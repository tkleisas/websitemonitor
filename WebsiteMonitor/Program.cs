using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.HttpOverrides;
using WebsiteMonitor.Filters;
using WebsiteMonitor.Data;
using WebsiteMonitor.Services;
using WebsiteMonitor.Models;
using WebsiteMonitor.Middleware;

/// <summary>
/// WebsiteMonitor - Main application entry point
/// 
/// This ASP.NET Core application provides website monitoring functionality with:
/// - Custom authentication system
/// - Background website monitoring service
/// - Real-time dashboard with HTMX
/// - Email notifications
/// - User management
/// </summary>
var builder = WebApplication.CreateBuilder(args);

// Authentication scheme constant - used throughout the application
const string CookieAuthScheme = "CookieAuth";

// Add services to the container.
builder.Services.AddRazorPages();

// Add memory cache for session management and performance
builder.Services.AddMemoryCache();

// Check if we're in test mode
var isTestEnvironment = builder.Configuration.GetValue<bool>("IsTestEnvironment", false);

if (isTestEnvironment)
{
    // For tests, use in-memory database
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseInMemoryDatabase("TestDatabase"));
}
else
{
    // Add SQLite database context for production/development
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
}

// Configure AppSettings from configuration
builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));

// Register application services with dependency injection
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IWebsiteService, WebsiteService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthorizationService, AuthorizationService>();
builder.Services.AddScoped<IHttpCheckerService, HttpCheckerService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IPasswordValidator, PasswordValidator>();

// Add background monitoring service (runs continuously)
builder.Services.AddHostedService<WebsiteMonitoringService>();

// Add HTTP client for website checks with custom configuration
builder.Services.AddHttpClient("WebsiteChecker")
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    });

// Configure authentication cookie with security settings
builder.Services.AddAuthentication(CookieAuthScheme)
    .AddCookie(CookieAuthScheme, options =>
    {
        options.Cookie.Name = builder.Configuration["AppSettings:CookieName"] ?? "WebsiteMonitor.Auth";
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(
            int.Parse(builder.Configuration["AppSettings:SessionTimeoutMinutes"] ?? "30"));
        
        // Security settings for the authentication cookie
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() 
            ? CookieSecurePolicy.SameAsRequest 
            : CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
    });

// Add authorization policies for role-based access control
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("UserOnly", policy => policy.RequireRole("User", "Admin"));
});

// Add global filters for authentication and CSRF protection
builder.Services.AddMvc(options =>
{
    options.Filters.Add<GlobalAuthorizationFilter>();
    options.Filters.Add<AutoValidateAntiforgeryTokenAttribute>();
});

// Configure forwarded headers for running behind a reverse proxy
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

// Use forwarded headers (must be first)
app.UseForwardedHeaders();

// Configure base path from environment variable or configuration
var basePath = builder.Configuration["BasePath"] ?? Environment.GetEnvironmentVariable("BASE_PATH");
if (!string.IsNullOrEmpty(basePath))
{
    app.UsePathBase(basePath);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Add custom security middleware
app.UseSecurityHeaders();          // Adds security headers (CSP, X-Frame-Options, etc.)
app.UseSecurityHardening();        // Additional security hardening
app.UseRateLimiting();             // Rate limiting for API endpoints

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

// Add custom authorization middleware for additional security checks
app.UseAuthorizationMiddleware();

if (!isTestEnvironment)
{
    // Initialize database with default admin user
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        var dbInitializer = new DbInitializer(
            dbContext,
            scope.ServiceProvider.GetRequiredService<IAuthService>(),
            scope.ServiceProvider.GetRequiredService<ILogger<DbInitializer>>());
        await dbInitializer.InitializeAsync();
    }
}

// Start the application
app.Run();