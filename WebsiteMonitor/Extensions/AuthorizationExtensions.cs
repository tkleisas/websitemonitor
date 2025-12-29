using System.Security.Claims;

namespace WebsiteMonitor.Extensions
{
    /// <summary>
    /// Extension methods for authorization and claims
    /// </summary>
    public static class AuthorizationExtensions
    {
        /// <summary>
        /// Gets the current user's ID from claims
        /// </summary>
        public static int? GetUserId(this ClaimsPrincipal user)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out var userId))
            {
                return userId;
            }
            return null;
        }

        /// <summary>
        /// Gets the current user's username from claims
        /// </summary>
        public static string? GetUsername(this ClaimsPrincipal user)
        {
            return user.FindFirst(ClaimTypes.Name)?.Value;
        }

        /// <summary>
        /// Gets the current user's email from claims
        /// </summary>
        public static string? GetEmail(this ClaimsPrincipal user)
        {
            return user.FindFirst("Email")?.Value;
        }

        /// <summary>
        /// Gets the current user's role from claims
        /// </summary>
        public static string? GetRole(this ClaimsPrincipal user)
        {
            return user.FindFirst(ClaimTypes.Role)?.Value;
        }

        /// <summary>
        /// Checks if the current user has a specific role
        /// </summary>
        public static bool IsInRole(this ClaimsPrincipal user, string role)
        {
            return user.HasClaim(ClaimTypes.Role, role);
        }

        /// <summary>
        /// Checks if the current user is an admin
        /// </summary>
        public static bool IsAdmin(this ClaimsPrincipal user)
        {
            return user.IsInRole("Admin");
        }

        /// <summary>
        /// Checks if the current user is a regular user
        /// </summary>
        public static bool IsUser(this ClaimsPrincipal user)
        {
            return user.IsInRole("User");
        }

        /// <summary>
        /// Checks if the current user is authenticated
        /// </summary>
        public static bool IsAuthenticated(this ClaimsPrincipal user)
        {
            return user.Identity?.IsAuthenticated ?? false;
        }
    }
}