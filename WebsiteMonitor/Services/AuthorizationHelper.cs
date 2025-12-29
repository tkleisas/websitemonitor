using System.Security.Claims;
using WebsiteMonitor.Extensions;
using WebsiteMonitor.Models;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Helper class for common authorization checks and operations
    /// </summary>
    public static class AuthorizationHelper
    {
        /// <summary>
        /// Checks if the current user can manage a specific user
        /// </summary>
        public static bool CanManageUser(ClaimsPrincipal currentUser, User targetUser)
        {
            if (currentUser == null || targetUser == null)
                return false;

            var currentUserId = currentUser.GetUserId();
            if (!currentUserId.HasValue)
                return false;

            // Admins can manage all users except themselves
            if (currentUser.IsAdmin())
            {
                return currentUserId.Value != targetUser.Id;
            }

            // Regular users can only manage themselves
            return currentUserId.Value == targetUser.Id;
        }

        /// <summary>
        /// Checks if the current user can delete a specific user
        /// </summary>
        public static bool CanDeleteUser(ClaimsPrincipal currentUser, User targetUser)
        {
            // Users cannot delete themselves
            var currentUserId = currentUser.GetUserId();
            if (currentUserId.HasValue && currentUserId.Value == targetUser.Id)
                return false;

            return CanManageUser(currentUser, targetUser);
        }

        /// <summary>
        /// Checks if the current user can access a website
        /// </summary>
        public static bool CanAccessWebsite(ClaimsPrincipal currentUser, Website website)
        {
            if (currentUser == null || website == null)
                return false;

            // Admins can access all websites
            if (currentUser.IsAdmin())
                return true;

            // Regular users can only access their own websites
            var currentUserId = currentUser.GetUserId();
            return currentUserId.HasValue && website.UserId == currentUserId.Value;
        }

        /// <summary>
        /// Checks if the current user can edit a website
        /// </summary>
        public static bool CanEditWebsite(ClaimsPrincipal currentUser, Website website)
        {
            return CanAccessWebsite(currentUser, website);
        }

        /// <summary>
        /// Checks if the current user can delete a website
        /// </summary>
        public static bool CanDeleteWebsite(ClaimsPrincipal currentUser, Website website)
        {
            return CanAccessWebsite(currentUser, website);
        }

        /// <summary>
        /// Gets a human-readable description of user permissions
        /// </summary>
        public static string GetPermissionDescription(ClaimsPrincipal user)
        {
            if (!user.IsAuthenticated())
                return "Not authenticated";

            if (user.IsAdmin())
                return "Administrator - Full system access";

            if (user.IsUser())
                return "Regular User - Limited access to own resources";

            return "Unknown role";
        }

        /// <summary>
        /// Validates if a role transition is allowed
        /// </summary>
        public static bool IsValidRoleTransition(string currentRole, string newRole, ClaimsPrincipal modifyingUser)
        {
            // Check if both roles are valid
            if (!IsValidRole(currentRole))
                return false;
            
            // Only admins can change roles
            if (!modifyingUser.IsAdmin())
                return false;

            // Check if new role is valid
            if (!IsValidRole(newRole))
                return false;

            return true;
        }

        /// <summary>
        /// Checks if a role is valid
        /// </summary>
        public static bool IsValidRole(string role)
        {
            // Valid roles are Admin and User
            return role == RoleConstants.Admin || role == RoleConstants.User;
        }

        /// <summary>
        /// Checks if the current user can change another user's role
        /// </summary>
        public static bool CanChangeUserRole(ClaimsPrincipal currentUser, User targetUser)
        {
            // Only admins can change roles
            if (!currentUser.IsAdmin())
                return false;

            // Cannot change your own role (prevent self-demotion)
            var currentUserId = currentUser.GetUserId();
            if (currentUserId.HasValue && currentUserId.Value == targetUser.Id)
                return false;

            return true;
        }

        /// <summary>
        /// Gets the default role for new users
        /// </summary>
        public static string GetDefaultRole()
        {
            return RoleConstants.DefaultRole;
        }

        /// <summary>
        /// Checks if a user has at least one of the specified roles
        /// </summary>
        public static bool HasAnyRole(ClaimsPrincipal user, params string[] roles)
        {
            foreach (var role in roles)
            {
                if (user.IsInRole(role))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Checks if a user has all of the specified roles
        /// </summary>
        public static bool HasAllRoles(ClaimsPrincipal user, params string[] roles)
        {
            foreach (var role in roles)
            {
                if (!user.IsInRole(role))
                    return false;
            }
            return true;
        }
    }
}