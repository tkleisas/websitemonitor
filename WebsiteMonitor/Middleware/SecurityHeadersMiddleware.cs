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
            // Add security headers
            context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
            context.Response.Headers.Append("X-Frame-Options", "DENY");
            context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
            context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
            
            // Content Security Policy (CSP) - adjust based on your needs
            var csp = "default-src 'self'; " +
                      "script-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com/ajax/libs/ https://unpkg.com/; " +
                      "style-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com/ajax/libs/; " +
                      "img-src 'self' data: https:; " +
                      "font-src 'self' https://cdnjs.cloudflare.com/ajax/libs/; " +
                      "connect-src 'self'; " +
                      "frame-ancestors 'none';";
            
            context.Response.Headers.Append("Content-Security-Policy", csp);
            
            // Feature Policy / Permissions Policy
            context.Response.Headers.Append("Permissions-Policy", 
                "camera=(), geolocation=(), microphone=(), payment=()");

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