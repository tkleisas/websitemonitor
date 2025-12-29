using WebsiteMonitor.Models;
using System.Security.Claims;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Service for user management operations (admin functions)
    /// </summary>
    public class UserService : IUserService
    {
        private readonly IAuthService _authService;
        private readonly ILogger<UserService> _logger;

        public UserService(IAuthService authService, ILogger<UserService> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        /// <summary>
        /// Gets all users in the system
        /// </summary>
        public async Task<List<User>> GetAllUsersAsync()
        {
            try
            {
                return await _authService.GetAllUsersAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all users");
                throw;
            }
        }

        /// <summary>
        /// Gets a user by ID
        /// </summary>
        public async Task<User?> GetUserByIdAsync(int id)
        {
            try
            {
                return await _authService.GetUserByIdAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by ID {UserId}", id);
                throw;
            }
        }

        /// <summary>
        /// Creates a new user
        /// </summary>
        public async Task<(bool Success, string? ErrorMessage)> CreateUserAsync(User user, string password)
        {
            try
            {
                return await _authService.CreateUserAsync(user, password);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user '{Username}'", user.Username);
                throw;
            }
        }

        /// <summary>
        /// Updates an existing user
        /// </summary>
        public async Task<(bool Success, string? ErrorMessage)> UpdateUserAsync(User user)
        {
            try
            {
                return await _authService.UpdateUserAsync(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user with ID {UserId}", user.Id);
                throw;
            }
        }

        /// <summary>
        /// Deletes a user
        /// </summary>
        public async Task<(bool Success, string? ErrorMessage)> DeleteUserAsync(int id, ClaimsPrincipal currentUser)
        {
            try
            {
                // Get current user to prevent self-deletion
                var currentUserEntity = await _authService.GetCurrentUserAsync(currentUser);
                if (currentUserEntity == null)
                {
                    return (false, "Current user not found");
                }

                // Prevent self-deletion
                if (currentUserEntity.Id == id)
                {
                    return (false, "You cannot delete your own account");
                }

                // Check if user exists
                var userToDelete = await _authService.GetUserByIdAsync(id);
                if (userToDelete == null)
                {
                    return (false, "User not found");
                }

                return await _authService.DeleteUserAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user with ID {UserId}", id);
                throw;
            }
        }

        /// <summary>
        /// Resets a user's password
        /// </summary>
        public async Task<(bool Success, string? ErrorMessage, string? NewPassword)> ResetUserPasswordAsync(int userId)
        {
            try
            {
                var user = await _authService.GetUserByIdAsync(userId);
                if (user == null)
                {
                    return (false, "User not found", null);
                }

                // Generate a random password
                var newPassword = GenerateRandomPassword();
                
                var (success, error) = await _authService.ResetPasswordAsync(userId, newPassword);
                return (success, error, success ? newPassword : null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting password for user ID {UserId}", userId);
                throw;
            }
        }

        /// <summary>
        /// Gets the current user from claims principal
        /// </summary>
        public async Task<User?> GetCurrentUserAsync(ClaimsPrincipal claimsPrincipal)
        {
            try
            {
                return await _authService.GetCurrentUserAsync(claimsPrincipal);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user from claims principal");
                throw;
            }
        }

        /// <summary>
        /// Checks if a user can be deleted (not self)
        /// </summary>
        public async Task<bool> CanDeleteUserAsync(int userId, ClaimsPrincipal currentUser)
        {
            try
            {
                var currentUserEntity = await _authService.GetCurrentUserAsync(currentUser);
                if (currentUserEntity == null)
                {
                    return false;
                }

                return currentUserEntity.Id != userId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if user can be deleted");
                return false;
            }
        }

        /// <summary>
        /// Gets user statistics
        /// </summary>
        public async Task<UserStatistics> GetUserStatisticsAsync()
        {
            try
            {
                var users = await _authService.GetAllUsersAsync();
                
                return new UserStatistics
                {
                    TotalUsers = users.Count,
                    ActiveUsers = users.Count(u => u.IsActive),
                    AdminUsers = users.Count(u => u.Role == RoleConstants.Admin),
                    UserUsers = users.Count(u => u.Role == RoleConstants.User),
                    RecentUsers = users.Count(u => u.CreatedAt > DateTime.UtcNow.AddDays(-30))
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user statistics");
                throw;
            }
        }

        /// <summary>
        /// Generates a random password
        /// </summary>
        private string GenerateRandomPassword()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!@#$%^&*";
            var random = new Random();
            var password = new char[12];
            
            for (int i = 0; i < password.Length; i++)
            {
                password[i] = chars[random.Next(chars.Length)];
            }
            
            return new string(password);
        }
    }

    /// <summary>
    /// User statistics data
    /// </summary>
    public class UserStatistics
    {
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int AdminUsers { get; set; }
        public int UserUsers { get; set; }
        public int RecentUsers { get; set; }
    }
}