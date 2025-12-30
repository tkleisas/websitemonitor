using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.DataProtection;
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

// Get base path from configuration (check multiple sources)
var basePath = builder.Configuration["AppSettings:BasePath"] 
    ?? builder.Configuration["BasePath"] 
    ?? Environment.GetEnvironmentVariable("BASE_PATH")
    ?? string.Empty;

// Ensure base path starts with / if not empty
if (!string.IsNullOrEmpty(basePath) && !basePath.StartsWith("/"))
{
    basePath = "/" + basePath;
}

// Remove trailing slash if present
if (basePath.Length > 1 && basePath.EndsWith("/"))
{
    basePath = basePath.TrimEnd('/');
}

// Add Razor Pages with authorization conventions
builder.Services.AddRazorPages(options =>
{
    // Require authentication for all pages by default
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
    options.Conventions.AuthorizeFolder("/Websites");
    
    // Allow anonymous access to specific pages
    options.Conventions.AllowAnonymousToPage("/Account/Login");
    options.Conventions.AllowAnonymousToPage("/Account/AccessDenied");
    options.Conventions.AllowAnonymousToPage("/Error");
});

// Add memory cache for session management and performance
builder.Services.AddMemoryCache();

// Configure Data Protection to persist keys
// This ensures antiforgery tokens survive container restarts
var dataProtectionPath = builder.Configuration["DataProtection:KeyPath"] 
    ?? Environment.GetEnvironmentVariable("DATA_PROTECTION_PATH")
    ?? Path.Combine(builder.Environment.ContentRootPath, "data", "keys");

// Ensure the directory exists
Directory.CreateDirectory(dataProtectionPath);

builder.Services.AddDataProtection()
    .SetApplicationName("WebsiteMonitor")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath));

// Configure Antiforgery with explicit cookie settings
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "WebsiteMonitor.Antiforgery";
    options.Cookie.Path = "/";  // Root path for broader compatibility
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // Allow both HTTP and HTTPS
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.HttpOnly = true;
    options.HeaderName = "RequestVerificationToken";
});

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
builder.Services.AddScoped<WebsiteMonitor.Services.IAuthorizationService, WebsiteMonitor.Services.AuthorizationService>();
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
        options.Cookie.Path = "/";  // Root path - critical for cookie to work with any base path
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(
            int.Parse(builder.Configuration["AppSettings:SessionTimeoutMinutes"] ?? "30"));
        
        // Security settings for the authentication cookie
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // Allow both HTTP and HTTPS
        options.Cookie.SameSite = SameSiteMode.Lax;
        
        // Handle redirect events to fix base path issues
        options.Events.OnRedirectToLogin = context =>
        {
            var redirectUri = context.Request.PathBase + "/Account/Login";
            context.Response.Redirect(redirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            var redirectUri = context.Request.PathBase + "/Account/AccessDenied";
            context.Response.Redirect(redirectUri);
            return Task.CompletedTask;
        };
    });

// Add authorization policies for role-based access control
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("UserOnly", policy => policy.RequireRole("User", "Admin"));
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

// Configure base path - this middleware sets PathBase for all requests
// This is needed when running behind a reverse proxy that strips the path prefix
if (!string.IsNullOrEmpty(basePath))
{
    app.Use((context, next) =>
    {
        context.Request.PathBase = new PathString(basePath);
        return next(context);
    });
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Add security headers middleware
app.UseSecurityHeaders();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

// Note: Removed UseAuthorizationMiddleware and UseSecurityHardening 
// to simplify the pipeline and fix login loop issues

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