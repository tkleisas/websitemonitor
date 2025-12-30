using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace WebsiteMonitor.Middleware
{
    /// <summary>
    /// Middleware to add security headers to HTTP responses
    /// </summary>
    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<SecurityHeadersMiddleware> _logger;

        public SecurityHeadersMiddleware(RequestDelegate next, ILogger<SecurityHeadersMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Don't add headers if response has already started
            if (!context.Response.HasStarted)
            {
                // Add security headers
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                context.Response.Headers["X-Frame-Options"] = "DENY";
                context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
                context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                
                // Content Security Policy (CSP) - includes all required CDN sources
                var csp = "default-src 'self'; " +
                          "script-src 'self' 'unsafe-inline' 'unsafe-eval' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com https://unpkg.com; " +
                          "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com; " +
                          "img-src 'self' data: https:; " +
                          "font-src 'self' data: https://cdn.jsdelivr.net https://cdnjs.cloudflare.com; " +
                          "connect-src 'self'; " +
                          "frame-ancestors 'none';";
                
                context.Response.Headers["Content-Security-Policy"] = csp;
                
                // Feature Policy / Permissions Policy
                context.Response.Headers["Permissions-Policy"] = 
                    "camera=(), geolocation=(), microphone=(), payment=()";
            }

            await _next(context);
        }
    }

    /// <summary>
    /// Extension methods for adding security headers middleware
    /// </summary>
    public static class SecurityHeadersMiddlewareExtensions
    {
        public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
        {
            return app.UseMiddleware<SecurityHeadersMiddleware>();
        }
    }
}