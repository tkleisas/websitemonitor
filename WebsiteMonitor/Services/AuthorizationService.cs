using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using WebsiteMonitor.Data;
using WebsiteMonitor.Models;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Service for handling authorization and permission checks
    /// </summary>
    public class AuthorizationService : IAuthorizationService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AuthorizationService> _logger;

        public AuthorizationService(
            ApplicationDbContext context,
            ILogger<AuthorizationService> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Checks if the current user has permission to access a website
        /// </summary>
        public async Task<bool> CanAccessWebsiteAsync(ClaimsPrincipal user, int websiteId)
        {
            try
            {
                var currentUser = await GetCurrentUserAsync(user);
                if (currentUser == null)
                {
                    return false;
                }

                // Admins can access all websites
                if (currentUser.Role == "Admin")
                {
                    return true;
                }

                // Regular users can only access their own websites
                var website = await _context.Websites.FindAsync(websiteId);
                if (website == null)
                {
                    return false;
                }

                return website.UserId == currentUser.Id;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking website access permission for website ID {WebsiteId}", websiteId);
                return false;
            }
        }

        /// <summary>
        /// Checks if the current user has permission to manage a user
        /// </summary>
        public async Task<bool> CanManageUserAsync(ClaimsPrincipal user, int targetUserId)
        {
            try
            {
                var currentUser = await GetCurrentUserAsync(user);
                if (currentUser == null)
                {
                    return false;
                }

                // Admins can manage all users except themselves (for delete operations)
                if (currentUser.Role == "Admin")
                {
                    return currentUser.Id != targetUserId;
                }

                // Regular users can only manage themselves
                return currentUser.Id == targetUserId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking user management permission for target user ID {TargetUserId}", targetUserId);
                return false;
            }
        }

        /// <summary>
        /// Checks if the current user has a specific role
        /// </summary>
        public bool HasRole(ClaimsPrincipal user, string role)
        {
            return user.IsInRole(role);
        }

        /// <summary>
        /// Checks if the current user is an admin
        /// </summary>
        public bool IsAdmin(ClaimsPrincipal user)
        {
            return HasRole(user, "Admin");
        }

        /// <summary>
        /// Checks if the current user is a regular user
        /// </summary>
        public bool IsUser(ClaimsPrincipal user)
        {
            return HasRole(user, "User");
        }

        /// <summary>
        /// Gets the current user from the database
        /// </summary>
        public async Task<User?> GetCurrentUserAsync(ClaimsPrincipal user)
        {
            try
            {
                var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                {
                    return null;
                }

                return await _context.Users.FindAsync(userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user from claims principal");
                return null;
            }
        }

        /// <summary>
        /// Validates if a role is valid (either "Admin" or "User")
        /// </summary>
        public bool IsValidRole(string role)
        {
            return role == "Admin" || role == "User";
        }

        /// <summary>
        /// Gets all valid roles
        /// </summary>
        public List<string> GetValidRoles()
        {
            return new List<string> { "Admin", "User" };
        }

        /// <summary>
        /// Checks if the current user can perform an action based on resource ownership
        /// </summary>
        public async Task<bool> CanPerformActionAsync(ClaimsPrincipal user, int resourceOwnerId)
        {
            try
            {
                var currentUser = await GetCurrentUserAsync(user);
                if (currentUser == null)
                {
                    return false;
                }

                // Admins can perform actions on any resource
                if (currentUser.Role == "Admin")
                {
                    return true;
                }

                // Regular users can only perform actions on their own resources
                return currentUser.Id == resourceOwnerId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking action permission for resource owner ID {ResourceOwnerId}", resourceOwnerId);
                return false;
            }
        }
    }

    /// <summary>
    /// Interface for authorization service
    /// </summary>
    public interface IAuthorizationService
    {
        Task<bool> CanAccessWebsiteAsync(ClaimsPrincipal user, int websiteId);
        Task<bool> CanManageUserAsync(ClaimsPrincipal user, int targetUserId);
        bool HasRole(ClaimsPrincipal user, string role);
        bool IsAdmin(ClaimsPrincipal user);
        bool IsUser(ClaimsPrincipal user);
        Task<User?> GetCurrentUserAsync(ClaimsPrincipal user);
        bool IsValidRole(string role);
        List<string> GetValidRoles();
        Task<bool> CanPerformActionAsync(ClaimsPrincipal user, int resourceOwnerId);
    }
}