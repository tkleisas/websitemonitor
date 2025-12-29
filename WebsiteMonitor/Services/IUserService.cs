using WebsiteMonitor.Models;
using System.Security.Claims;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Interface for user management operations (admin functions)
    /// </summary>
    public interface IUserService
    {
        /// <summary>
        /// Gets all users in the system
        /// </summary>
        Task<List<User>> GetAllUsersAsync();

        /// <summary>
        /// Gets a user by ID
        /// </summary>
        Task<User?> GetUserByIdAsync(int id);

        /// <summary>
        /// Creates a new user
        /// </summary>
        Task<(bool Success, string? ErrorMessage)> CreateUserAsync(User user, string password);

        /// <summary>
        /// Updates an existing user
        /// </summary>
        Task<(bool Success, string? ErrorMessage)> UpdateUserAsync(User user);

        /// <summary>
        /// Deletes a user with self-deletion prevention
        /// </summary>
        Task<(bool Success, string? ErrorMessage)> DeleteUserAsync(int id, ClaimsPrincipal currentUser);

        /// <summary>
        /// Resets a user's password and returns the new password
        /// </summary>
        Task<(bool Success, string? ErrorMessage, string? NewPassword)> ResetUserPasswordAsync(int userId);

        /// <summary>
        /// Gets the current user from claims principal
        /// </summary>
        Task<User?> GetCurrentUserAsync(ClaimsPrincipal claimsPrincipal);

        /// <summary>
        /// Checks if a user can be deleted (not self)
        /// </summary>
        Task<bool> CanDeleteUserAsync(int userId, ClaimsPrincipal currentUser);

        /// <summary>
        /// Gets user statistics
        /// </summary>
        Task<UserStatistics> GetUserStatisticsAsync();
    }
}