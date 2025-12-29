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
        private static readonly ConcurrentDictionary<string, ClientRequestInfo> _clientRequests = new();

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
            if (path.StartsWithSegments("/Account/Login", StringComparison.OrdinalIgnoreCase) && 
                context.Request.Method == "POST")
            {
                var loginKey = $"login_{clientIp}";
                var loginAttempts = _cache.GetOrCreate(loginKey, entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15);
                    return 0;
                });

                if (loginAttempts >= 5) // Max 5 attempts per 15 minutes
                {
                    _logger.LogWarning("Rate limit exceeded for login attempts from IP: {ClientIp}", clientIp);
                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    await context.Response.WriteAsync("Too many login attempts. Please try again later.");
                    return;
                }

                // Increment login attempts
                _cache.Set(loginKey, loginAttempts + 1, TimeSpan.FromMinutes(15));
            }

            // General rate limiting for API endpoints
            if (path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
            {
                var apiKey = $"api_{clientIp}";
                var apiRequests = _cache.GetOrCreate(apiKey, entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
                    return 0;
                });

                if (apiRequests >= 60) // Max 60 requests per minute
                {
                    _logger.LogWarning("Rate limit exceeded for API requests from IP: {ClientIp}", clientIp);
                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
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

            return skipPaths.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));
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

            return ip ?? "unknown";
        }

        private class ClientRequestInfo
        {
            public int RequestCount { get; set; }
            public DateTime FirstRequestTime { get; set; }
            public DateTime LastRequestTime { get; set; }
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