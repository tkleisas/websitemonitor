using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace WebsiteMonitor.Middleware
{
    /// <summary>
    /// Middleware for additional security hardening measures
    /// </summary>
    public class SecurityHardeningMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<SecurityHardeningMiddleware> _logger;

        public SecurityHardeningMiddleware(RequestDelegate next, ILogger<SecurityHardeningMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Remove server header
            context.Response.Headers.Remove("Server");
            context.Response.Headers.Remove("X-Powered-By");
            context.Response.Headers.Remove("X-AspNet-Version");
            context.Response.Headers.Remove("X-AspNetMvc-Version");

            // Add security headers that might be missing
            context.Response.Headers.Append("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
            context.Response.Headers.Append("Cache-Control", "no-cache, no-store, must-revalidate");
            context.Response.Headers.Append("Pragma", "no-cache");
            context.Response.Headers.Append("Expires", "0");

            // Protect against clickjacking
            context.Response.Headers.Append("X-Frame-Options", "DENY");

            // Protect against MIME type sniffing
            context.Response.Headers.Append("X-Content-Type-Options", "nosniff");

            // Enable XSS protection
            context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");

            // Referrer policy
            context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

            // Feature policy / permissions policy
            context.Response.Headers.Append("Permissions-Policy", 
                "accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()");

            // Validate request headers for common attacks
            await ValidateRequestHeaders(context);

            await _next(context);
        }

        private async Task ValidateRequestHeaders(HttpContext context)
        {
            var request = context.Request;

            // Check for suspicious headers
            if (request.Headers.ContainsKey("X-Forwarded-Host") || 
                request.Headers.ContainsKey("X-Original-URL") ||
                request.Headers.ContainsKey("X-Rewrite-URL"))
            {
                _logger.LogWarning("Suspicious header detected in request from {RemoteIp}", 
                    context.Connection.RemoteIpAddress);
            }

            // Check for overly long headers (potential buffer overflow attempts)
            foreach (var header in request.Headers)
            {
                if (header.Value.ToString().Length > 4096) // 4KB max per header
                {
                    _logger.LogWarning("Overly long header detected: {HeaderName} from {RemoteIp}", 
                        header.Key, context.Connection.RemoteIpAddress);
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsync("Bad Request");
                    return;
                }
            }

            // Check for SQL injection patterns in query string
            if (!string.IsNullOrEmpty(request.QueryString.Value))
            {
                var queryString = request.QueryString.Value.ToUpperInvariant();
                var sqlInjectionPatterns = new[] 
                {
                    "UNION SELECT", "OR 1=1", "OR '1'='1'", "DROP TABLE", 
                    "DELETE FROM", "INSERT INTO", "UPDATE SET", "--", "/*", "*/"
                };

                foreach (var pattern in sqlInjectionPatterns)
                {
                    if (queryString.Contains(pattern))
                    {
                        _logger.LogWarning("Potential SQL injection attempt detected in query string from {RemoteIp}: {Pattern}", 
                            context.Connection.RemoteIpAddress, pattern);
                        context.Response.StatusCode = StatusCodes.Status400BadRequest;
                        await context.Response.WriteAsync("Bad Request");
                        return;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Extension methods for adding security hardening middleware
    /// </summary>
    public static class SecurityHardeningMiddlewareExtensions
    {
        public static IApplicationBuilder UseSecurityHardening(this IApplicationBuilder app)
        {
            return app.UseMiddleware<SecurityHardeningMiddleware>();
        }
    }
}