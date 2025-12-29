namespace WebsiteMonitor.Models
{
    /// <summary>
    /// Constants for user roles
    /// </summary>
    public static class RoleConstants
    {
        /// <summary>
        /// Administrator role with full access
        /// </summary>
        public const string Admin = "Admin";
        
        /// <summary>
        /// Regular user role with limited access
        /// </summary>
        public const string User = "User";
        
        /// <summary>
        /// Gets all valid roles
        /// </summary>
        public static readonly string[] AllRoles = { Admin, User };
        
        /// <summary>
        /// Checks if a role is valid
        /// </summary>
        public static bool IsValidRole(string role)
        {
            return AllRoles.Contains(role);
        }
        
        /// <summary>
        /// Gets the default role for new users
        /// </summary>
        public static string DefaultRole => User;
    }
}