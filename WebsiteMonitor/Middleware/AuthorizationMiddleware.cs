using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Middleware
{
    /// <summary>
    /// Middleware for additional authorization checks and security headers
    /// </summary>
    public class AuthorizationMiddleware
    {
        private const string CookieAuthScheme = "CookieAuth";
        
        private readonly RequestDelegate _next;
        private readonly ILogger<AuthorizationMiddleware> _logger;

        public AuthorizationMiddleware(
            RequestDelegate next,
            ILogger<AuthorizationMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, IAuthorizationService authorizationService)
        {
            // Add security headers
            AddSecurityHeaders(context);

            // Check for authorization bypass attempts
            await CheckAuthorizationBypass(context, authorizationService);

            // Continue with the request pipeline
            await _next(context);
        }

        /// <summary>
        /// Adds security headers to the response
        /// </summary>
        private void AddSecurityHeaders(HttpContext context)
        {
            var response = context.Response;

            // Prevent clickjacking
            response.Headers["X-Frame-Options"] = "DENY";

            // Enable XSS protection
            response.Headers["X-XSS-Protection"] = "1; mode=block";

            // Prevent MIME type sniffing
            response.Headers["X-Content-Type-Options"] = "nosniff";

            // Referrer policy
            response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

            // Content Security Policy (basic)
            response.Headers["Content-Security-Policy"] = 
                "default-src 'self'; " +
                "script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net; " +
                "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net; " +
                "img-src 'self' data: https:; " +
                "font-src 'self' https://cdn.jsdelivr.net;";
        }

        /// <summary>
        /// Checks for authorization bypass attempts
        /// </summary>
        private async Task CheckAuthorizationBypass(HttpContext context, IAuthorizationService authorizationService)
        {
            // Only check authenticated requests
            if (!context.User.Identity?.IsAuthenticated ?? true)
            {
                return;
            }

            try
            {
                var user = await authorizationService.GetCurrentUserAsync(context.User);
                if (user == null)
                {
                    _logger.LogWarning("User authenticated but not found in database. Possible session hijacking or stale session.");
                    
                    // Sign out the user since their account no longer exists
                    await context.SignOutAsync(CookieAuthScheme);
                    
                    // Redirect to login
                    context.Response.Redirect("/Account/Login");
                    return;
                }

                // Check if user is active
                if (!user.IsActive)
                {
                    _logger.LogWarning("Inactive user {Username} attempted to access the system", user.Username);
                    
                    // Sign out the inactive user
                    await context.SignOutAsync(CookieAuthScheme);
                    
                    // Redirect to login with error message
                    context.Response.Redirect("/Account/Login?error=account_inactive");
                    return;
                }

                // Log admin access for auditing
                if (user.Role == "Admin")
                {
                    var path = context.Request.Path;
                    if (path.HasValue && !path.Value.Contains("/Admin/"))
                    {
                        _logger.LogInformation("Admin user {Username} accessed non-admin path: {Path}", 
                            user.Username, path.Value);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during authorization check");
                // Don't block the request on middleware errors
            }
        }
    }

    /// <summary>
    /// Extension method for adding authorization middleware
    /// </summary>
    public static class AuthorizationMiddlewareExtensions
    {
        public static IApplicationBuilder UseAuthorizationMiddleware(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<AuthorizationMiddleware>();
        }
    }
}