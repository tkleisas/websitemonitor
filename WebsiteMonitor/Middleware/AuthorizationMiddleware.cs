using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Middleware
{
    /// <summary>
    /// Middleware for additional authorization checks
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
            // Check for authorization bypass attempts (returns true if should continue, false if redirected)
            if (!await CheckAuthorizationBypass(context, authorizationService))
            {
                return; // Request was handled (redirected)
            }

            // Continue with the request pipeline
            await _next(context);
        }

        /// <summary>
        /// Gets the full path including the base path
        /// </summary>
        private static string GetFullPath(HttpContext context, string relativePath)
        {
            var pathBase = context.Request.PathBase.Value ?? string.Empty;
            return $"{pathBase}{relativePath}";
        }

        /// <summary>
        /// Checks for authorization bypass attempts
        /// </summary>
        /// <returns>True if request should continue, false if it was redirected</returns>
        private async Task<bool> CheckAuthorizationBypass(HttpContext context, IAuthorizationService authorizationService)
        {
            // Skip check for non-authenticated users
            if (context.User.Identity?.IsAuthenticated != true)
            {
                return true;
            }

            // Skip check for static files and account pages
            var path = context.Request.Path.Value ?? "";
            if (path.Contains("/Account/", StringComparison.OrdinalIgnoreCase) ||
                path.Contains("/css/", StringComparison.OrdinalIgnoreCase) ||
                path.Contains("/js/", StringComparison.OrdinalIgnoreCase) ||
                path.Contains("/lib/", StringComparison.OrdinalIgnoreCase) ||
                path.Contains(".", StringComparison.OrdinalIgnoreCase)) // Skip files with extensions
            {
                return true;
            }

            try
            {
                var user = await authorizationService.GetCurrentUserAsync(context.User);
                if (user == null)
                {
                    _logger.LogWarning("User authenticated but not found in database. Signing out.");
                    
                    // Sign out the user since their account no longer exists
                    await context.SignOutAsync(CookieAuthScheme);
                    
                    // Redirect to login (include base path)
                    context.Response.Redirect(GetFullPath(context, "/Account/Login"));
                    return false;
                }

                // Check if user is active
                if (!user.IsActive)
                {
                    _logger.LogWarning("Inactive user {Username} attempted to access the system", user.Username);
                    
                    // Sign out the inactive user
                    await context.SignOutAsync(CookieAuthScheme);
                    
                    // Redirect to login with error message (include base path)
                    context.Response.Redirect(GetFullPath(context, "/Account/Login?error=account_inactive"));
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during authorization check - allowing request to continue");
                // Don't block the request on middleware errors
                return true;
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