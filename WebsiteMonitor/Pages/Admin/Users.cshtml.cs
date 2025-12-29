using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using WebsiteMonitor.Filters;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Admin
{
    [RequireAdmin]
    public class UsersModel : PageModel
    {
        private readonly IUserService _userService;
        private readonly ILogger<UsersModel> _logger;

        public UsersModel(IUserService userService, ILogger<UsersModel> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        public List<User> Users { get; set; } = new();
        public int? CurrentUserId { get; set; }
        public UserStatistics? Statistics { get; set; }

        public async Task OnGetAsync()
        {
            try
            {
                Users = await _userService.GetAllUsersAsync();
                
                // Get current user ID for self-deletion prevention
                var currentUser = await _userService.GetCurrentUserAsync(User);
                CurrentUserId = currentUser?.Id;

                // Get statistics
                Statistics = await _userService.GetUserStatisticsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading users");
                ModelState.AddModelError(string.Empty, "Error loading users. Please try again.");
            }
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            try
            {
                var (success, error) = await _userService.DeleteUserAsync(id, User);
                if (success)
                {
                    var userToDelete = await _userService.GetUserByIdAsync(id);
                    
                    // If it's an HTMX request, return partial content
                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        // Return updated users list
                        var users = await _userService.GetAllUsersAsync();
                        var currentUser = await _userService.GetCurrentUserAsync(User);
                        var currentUserId = currentUser?.Id;
                        
                        return Partial("_UsersTablePartial", new UsersTablePartialModel
                        {
                            Users = users,
                            CurrentUserId = currentUserId
                        });
                    }
                    
                    TempData["SuccessMessage"] = $"User '{userToDelete?.Username}' deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = error ?? "Failed to delete user.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user");
                TempData["ErrorMessage"] = "Error deleting user. Please try again.";
            }

            return RedirectToPage();
        }
    }

    public class UsersTablePartialModel
    {
        public List<User> Users { get; set; } = new();
        public int? CurrentUserId { get; set; }
    }
}