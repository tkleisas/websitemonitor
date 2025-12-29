using Microsoft.EntityFrameworkCore;
using WebsiteMonitor.Data;
using WebsiteMonitor.Models;
using System.Security.Claims;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Authentication service for user management and authentication
    /// 
    /// This service provides:
    /// - User authentication with BCrypt password hashing
    /// - User management (CRUD operations)
    /// - Password validation and reset functionality
    /// - Default admin user initialization
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IPasswordValidator _passwordValidator;
        private readonly ILogger<AuthService> _logger;
        private readonly IConfiguration _configuration;

        /// <summary>
        /// Initializes a new instance of the AuthService class
        /// </summary>
        /// <param name="context">Database context for user data</param>
        /// <param name="passwordHasher">Password hashing service</param>
        /// <param name="passwordValidator">Password validation service</param>
        /// <param name="logger">Logger for authentication events</param>
        /// <param name="configuration">Application configuration</param>
        public AuthService(
            ApplicationDbContext context,
            IPasswordHasher passwordHasher,
            IPasswordValidator passwordValidator,
            ILogger<AuthService> logger,
            IConfiguration configuration)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _passwordValidator = passwordValidator;
            _logger = logger;
            _configuration = configuration;
        }

        /// <summary>
        /// Authenticates a user with username and password
        /// </summary>
        /// <param name="username">The username to authenticate</param>
        /// <param name="password">The password to verify</param>
        /// <returns>The authenticated user if successful, null otherwise</returns>
        /// <remarks>
        /// This method:
        /// 1. Finds the user by username (case-sensitive)
        /// 2. Verifies the password using BCrypt
        /// 3. Updates the last login timestamp
        /// 4. Returns the user object if authentication succeeds
        /// </remarks>
        public async Task<User?> AuthenticateAsync(string username, string password)
        {
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == username && u.IsActive);

                if (user == null)
                {
                    _logger.LogWarning("Authentication failed: User '{Username}' not found or inactive", username);
                    return null;
                }

                if (!_passwordHasher.VerifyPassword(password, user.PasswordHash))
                {
                    _logger.LogWarning("Authentication failed: Invalid password for user '{Username}'", username);
                    return null;
                }

                // Update last login time
                user.LastLoginAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User '{Username}' authenticated successfully", username);
                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error authenticating user '{Username}'", username);
                return null;
            }
        }

        /// <summary>
        /// Gets a user by ID
        /// </summary>
        /// <param name="id">The user ID to look up</param>
        /// <returns>The user if found, null otherwise</returns>
        public async Task<User?> GetUserByIdAsync(int id)
        {
            try
            {
                return await _context.Users.FindAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by ID {UserId}", id);
                return null;
            }
        }

        /// <summary>
        /// Gets a user by username
        /// </summary>
        /// <param name="username">The username to look up</param>
        /// <returns>The user if found, null otherwise</returns>
        public async Task<User?> GetUserByUsernameAsync(string username)
        {
            try
            {
                return await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == username);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by username '{Username}'", username);
                return null;
            }
        }

        /// <summary>
        /// Creates a new user with the specified password
        /// </summary>
        /// <param name="user">The user object to create</param>
        /// <param name="password">The plain text password for the user</param>
        /// <returns>A tuple indicating success and any error message</returns>
        /// <remarks>
        /// This method validates:
        /// 1. Username uniqueness
        /// 2. Email uniqueness (if provided)
        /// 3. Password strength requirements
        /// 4. Valid role assignment
        /// </remarks>
        public async Task<(bool Success, string? ErrorMessage)> CreateUserAsync(User user, string password)
        {
            try
            {
                // Check if username already exists
                var existingUser = await GetUserByUsernameAsync(user.Username);
                if (existingUser != null)
                {
                    var error = $"Username '{user.Username}' already exists";
                    _logger.LogWarning("Cannot create user: {Error}", error);
                    return (false, error);
                }

                // Check if email already exists (if provided)
                if (!string.IsNullOrWhiteSpace(user.Email))
                {
                    var existingEmail = await _context.Users
                        .FirstOrDefaultAsync(u => u.Email == user.Email);
                    if (existingEmail != null)
                    {
                        var error = $"Email '{user.Email}' already exists";
                        _logger.LogWarning("Cannot create user: {Error}", error);
                        return (false, error);
                    }
                }

                // Validate password strength
                var passwordValidation = _passwordValidator.Validate(password);
                if (!passwordValidation.IsValid)
                {
                    _logger.LogWarning("Cannot create user: Password validation failed - {Error}", passwordValidation.ErrorMessage);
                    return (false, passwordValidation.ErrorMessage);
                }

                // Hash the password using BCrypt
                user.PasswordHash = _passwordHasher.HashPassword(password);
                user.CreatedAt = DateTime.UtcNow;
                user.IsActive = true;

                // Validate role
                if (!RoleConstants.IsValidRole(user.Role))
                {
                    user.Role = RoleConstants.DefaultRole; // Default to User role
                }

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User '{Username}' created successfully with role '{Role}'", 
                    user.Username, user.Role);
                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user '{Username}'", user.Username);
                return (false, "An error occurred while creating the user");
            }
        }

        /// <summary>
        /// Updates an existing user's information
        /// </summary>
        /// <param name="user">The updated user object</param>
        /// <returns>A tuple indicating success and any error message</returns>
        /// <remarks>
        /// Note: This method does not update password. Use ChangePasswordAsync for password changes.
        /// </remarks>
        public async Task<(bool Success, string? ErrorMessage)> UpdateUserAsync(User user)
        {
            try
            {
                var existingUser = await _context.Users.FindAsync(user.Id);
                if (existingUser == null)
                {
                    var error = $"User with ID {user.Id} not found";
                    _logger.LogWarning("Cannot update user: {Error}", error);
                    return (false, error);
                }

                // Check if username is being changed and if new username already exists
                if (existingUser.Username != user.Username)
                {
                    var usernameExists = await _context.Users
                        .AnyAsync(u => u.Username == user.Username && u.Id != user.Id);
                    if (usernameExists)
                    {
                        var error = $"Username '{user.Username}' already exists";
                        _logger.LogWarning("Cannot update user: {Error}", error);
                        return (false, error);
                    }
                }

                // Check if email is being changed and if new email already exists
                if (existingUser.Email != user.Email && !string.IsNullOrWhiteSpace(user.Email))
                {
                    var emailExists = await _context.Users
                        .AnyAsync(u => u.Email == user.Email && u.Id != user.Id);
                    if (emailExists)
                    {
                        var error = $"Email '{user.Email}' already exists";
                        _logger.LogWarning("Cannot update user: {Error}", error);
                        return (false, error);
                    }
                }

                // Update user properties (excluding password hash, created date, and last login)
                existingUser.Username = user.Username;
                existingUser.Email = user.Email;
                existingUser.Role = user.Role;
                existingUser.IsActive = user.IsActive;

                // Validate role
                if (!RoleConstants.IsValidRole(existingUser.Role))
                {
                    existingUser.Role = RoleConstants.DefaultRole;
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("User '{Username}' updated successfully", user.Username);
                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user with ID {UserId}", user.Id);
                return (false, "An error occurred while updating the user");
            }
        }

        /// <summary>
        /// Deletes a user by ID
        /// </summary>
        /// <param name="id">The ID of the user to delete</param>
        /// <returns>A tuple indicating success and any error message</returns>
        /// <remarks>
        /// Note: This is a hard delete. Consider implementing soft delete for production.
        /// </remarks>
        public async Task<(bool Success, string? ErrorMessage)> DeleteUserAsync(int id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                {
                    var error = $"User with ID {id} not found";
                    _logger.LogWarning("Cannot delete user: {Error}", error);
                    return (false, error);
                }

                _context.Users.Remove(user);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User '{Username}' deleted successfully", user.Username);
                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user with ID {UserId}", id);
                return (false, "An error occurred while deleting the user");
            }
        }

        /// <summary>
        /// Gets all users in the system
        /// </summary>
        /// <returns>A list of all users, ordered by username</returns>
        public async Task<List<User>> GetAllUsersAsync()
        {
            try
            {
                return await _context.Users
                    .OrderBy(u => u.Username)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all users");
                return new List<User>();
            }
        }

        /// <summary>
        /// Initializes the default admin user if it doesn't exist
        /// </summary>
        /// <remarks>
        /// This method is called during application startup to ensure
        /// there's always at least one admin user in the system.
        /// </remarks>
        public async Task InitializeDefaultAdminAsync()
        {
            try
            {
                var adminUsername = _configuration["AppSettings:AdminUsername"] ?? "admin";
                var adminPassword = _configuration["AppSettings:AdminPassword"] ?? "Not!$3cur3";

                var existingAdmin = await GetUserByUsernameAsync(adminUsername);
                if (existingAdmin == null)
                {
                    var adminUser = new User
                    {
                        Username = adminUsername,
                        Email = "admin@websitemonitor.com",
                        Role = RoleConstants.Admin,
                        IsActive = true
                    };

                    var (success, error) = await CreateUserAsync(adminUser, adminPassword);
                    if (success)
                    {
                        _logger.LogInformation("Default admin user '{Username}' created", adminUsername);
                    }
                    else
                    {
                        _logger.LogError("Failed to create default admin user: {Error}", error);
                    }
                }
                else
                {
                    _logger.LogDebug("Default admin user '{Username}' already exists", adminUsername);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing default admin user");
            }
        }

        /// <summary>
        /// Changes a user's password
        /// </summary>
        /// <param name="userId">The ID of the user changing their password</param>
        /// <param name="currentPassword">The user's current password</param>
        /// <param name="newPassword">The new password to set</param>
        /// <returns>A tuple indicating success and any error message</returns>
        /// <remarks>
        /// This method requires the user to provide their current password
        /// for verification before changing to the new password.
        /// </remarks>
        public async Task<(bool Success, string? ErrorMessage)> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    var error = $"User with ID {userId} not found";
                    _logger.LogWarning("Cannot change password: {Error}", error);
                    return (false, error);
                }

                // Verify current password
                if (!_passwordHasher.VerifyPassword(currentPassword, user.PasswordHash))
                {
                    var error = "Current password is incorrect";
                    _logger.LogWarning("Cannot change password: {Error} for user ID {UserId}", error, userId);
                    return (false, error);
                }

                // Validate new password strength
                var passwordValidation = _passwordValidator.Validate(newPassword);
                if (!passwordValidation.IsValid)
                {
                    _logger.LogWarning("Cannot change password: Password validation failed - {Error}", passwordValidation.ErrorMessage);
                    return (false, passwordValidation.ErrorMessage);
                }

                // Hash new password
                user.PasswordHash = _passwordHasher.HashPassword(newPassword);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Password changed successfully for user '{Username}'", user.Username);
                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password for user ID {UserId}", userId);
                return (false, "An error occurred while changing the password");
            }
        }

        /// <summary>
        /// Resets a user's password (admin function)
        /// </summary>
        /// <param name="userId">The ID of the user to reset password for</param>
        /// <param name="newPassword">The new password to set</param>
        /// <returns>A tuple indicating success and any error message</returns>
        /// <remarks>
        /// This method is for administrators to reset passwords without
        /// requiring the current password. Use with caution.
        /// </remarks>
        public async Task<(bool Success, string? ErrorMessage)> ResetPasswordAsync(int userId, string newPassword)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    var error = $"User with ID {userId} not found";
                    _logger.LogWarning("Cannot reset password: {Error}", error);
                    return (false, error);
                }

                // Validate new password strength
                var passwordValidation = _passwordValidator.Validate(newPassword);
                if (!passwordValidation.IsValid)
                {
                    _logger.LogWarning("Cannot reset password: Password validation failed - {Error}", passwordValidation.ErrorMessage);
                    return (false, passwordValidation.ErrorMessage);
                }

                // Hash new password
                user.PasswordHash = _passwordHasher.HashPassword(newPassword);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Password reset successfully for user '{Username}'", user.Username);
                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting password for user ID {UserId}", userId);
                return (false, "An error occurred while resetting the password");
            }
        }

        /// <summary>
        /// Gets the current user from the claims principal
        /// </summary>
        /// <param name="claimsPrincipal">The current HTTP context's claims principal</param>
        /// <returns>The current user if authenticated, null otherwise</returns>
        public async Task<User?> GetCurrentUserAsync(ClaimsPrincipal claimsPrincipal)
        {
            try
            {
                var userIdClaim = claimsPrincipal.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                {
                    return null;
                }

                return await GetUserByIdAsync(userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user from claims principal");
                return null;
            }
        }
    }
}