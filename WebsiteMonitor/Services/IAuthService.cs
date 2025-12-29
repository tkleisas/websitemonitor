using WebsiteMonitor.Models;
using System.Security.Claims;

namespace WebsiteMonitor.Services
{
    public interface IAuthService
    {
        Task<User?> AuthenticateAsync(string username, string password);
        Task<User?> GetUserByIdAsync(int id);
        Task<User?> GetUserByUsernameAsync(string username);
        Task<(bool Success, string? ErrorMessage)> CreateUserAsync(User user, string password);
        Task<(bool Success, string? ErrorMessage)> UpdateUserAsync(User user);
        Task<(bool Success, string? ErrorMessage)> DeleteUserAsync(int id);
        Task<List<User>> GetAllUsersAsync();
        Task InitializeDefaultAdminAsync();
        Task<(bool Success, string? ErrorMessage)> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
        Task<(bool Success, string? ErrorMessage)> ResetPasswordAsync(int userId, string newPassword);
        Task<User?> GetCurrentUserAsync(ClaimsPrincipal user);
    }
}