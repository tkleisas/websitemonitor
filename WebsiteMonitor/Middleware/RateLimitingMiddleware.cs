using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace WebsiteMonitor.Middleware
{
    /// <summary>
    /// Middleware for rate limiting requests to prevent abuse
    /// </summary>
    public class RateLimitingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RateLimitingMiddleware> _logger;
        private readonly IMemoryCache _cache;

        public RateLimitingMiddleware(RequestDelegate next, ILogger<RateLimitingMiddleware> logger, IMemoryCache cache)
        {
            _next = next;
            _logger = logger;
            _cache = cache;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var clientIp = GetClientIp(context);
            var path = context.Request.Path;

            // Skip rate limiting for static files and non-sensitive endpoints
            if (ShouldSkipRateLimiting(path))
            {
                await _next(context);
                return;
            }

            // Apply stricter rate limiting to login endpoint
            if (path.Value?.EndsWith("/Account/Login", StringComparison.OrdinalIgnoreCase) == true && 
                context.Request.Method == "POST")
            {
                var loginKey = $"login_{clientIp}";
                var loginAttempts = _cache.Get<int?>(loginKey) ?? 0;

                if (loginAttempts >= 10) // Max 10 attempts per 15 minutes
                {
                    _logger.LogWarning("Rate limit exceeded for login attempts from IP: {ClientIp}", clientIp);
                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.Response.ContentType = "text/plain";
                    await context.Response.WriteAsync("Too many login attempts. Please try again later.");
                    return;
                }

                // Increment login attempts before processing
                _cache.Set(loginKey, loginAttempts + 1, TimeSpan.FromMinutes(15));
            }

            // General rate limiting for API endpoints
            if (path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
            {
                var apiKey = $"api_{clientIp}";
                var apiRequests = _cache.Get<int?>(apiKey) ?? 0;

                if (apiRequests >= 60) // Max 60 requests per minute
                {
                    _logger.LogWarning("Rate limit exceeded for API requests from IP: {ClientIp}", clientIp);
                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.Response.ContentType = "text/plain";
                    await context.Response.WriteAsync("Too many requests. Please slow down.");
                    return;
                }

                // Increment API requests
                _cache.Set(apiKey, apiRequests + 1, TimeSpan.FromMinutes(1));
            }

            await _next(context);
        }

        private static bool ShouldSkipRateLimiting(PathString path)
        {
            // Skip rate limiting for static files and health checks
            var skipPaths = new[]
            {
                "/favicon.ico",
                "/css/",
                "/js/",
                "/lib/",
                "/images/",
                "/health",
                "/healthz",
                "/ready"
            };

            var pathValue = path.Value ?? "";
            return skipPaths.Any(p => pathValue.Contains(p, StringComparison.OrdinalIgnoreCase));
        }

        private static string GetClientIp(HttpContext context)
        {
            // Try to get the real client IP behind proxies
            var ip = context.Connection.RemoteIpAddress?.ToString();

            // Check for X-Forwarded-For header (common with proxies)
            if (context.Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedFor))
            {
                ip = forwardedFor.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault()?.Trim();
            }

            // Check for X-Real-IP header (nginx)
            if (string.IsNullOrEmpty(ip) && context.Request.Headers.TryGetValue("X-Real-IP", out var realIp))
            {
                ip = realIp.ToString().Trim();
            }

            return ip ?? "unknown";
        }
    }

    /// <summary>
    /// Extension methods for adding rate limiting middleware
    /// </summary>
    public static class RateLimitingMiddlewareExtensions
    {
        public static IApplicationBuilder UseRateLimiting(this IApplicationBuilder app)
        {
            return app.UseMiddleware<RateLimitingMiddleware>();
        }
    }
}