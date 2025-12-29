using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using WebsiteMonitor.Filters;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Admin
{
    [RequireAdmin]
    public class EditModel : PageModel
    {
        private readonly IUserService _userService;
        private readonly ILogger<EditModel> _logger;

        public EditModel(IUserService userService, ILogger<EditModel> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        [BindProperty]
        public EditUserModel UserModel { get; set; } = new();

        public class EditUserModel
        {
            public int Id { get; set; }

            [Required]
            [StringLength(100)]
            public string Username { get; set; } = string.Empty;

            [EmailAddress]
            [StringLength(200)]
            public string? Email { get; set; }

            [Required]
            public string Role { get; set; } = "User";

            public bool IsActive { get; set; } = true;
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(id);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToPage("Users");
                }

                UserModel = new EditUserModel
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    Role = user.Role,
                    IsActive = user.IsActive
                };

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading user for editing");
                TempData["ErrorMessage"] = "Error loading user. Please try again.";
                return RedirectToPage("Users");
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                var user = new User
                {
                    Id = UserModel.Id,
                    Username = UserModel.Username,
                    Email = UserModel.Email,
                    Role = UserModel.Role,
                    IsActive = UserModel.IsActive
                };

                var (success, error) = await _userService.UpdateUserAsync(user);
                if (success)
                {
                    TempData["SuccessMessage"] = $"User '{UserModel.Username}' updated successfully.";
                    return RedirectToPage("Users");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, error ?? "Failed to update user.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user");
                ModelState.AddModelError(string.Empty, "Error updating user. Please try again.");
            }

            return Page();
        }

        public async Task<IActionResult> OnPostResetPasswordAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                var (success, error, newPassword) = await _userService.ResetUserPasswordAsync(UserModel.Id);
                if (success)
                {
                    TempData["SuccessMessage"] = $"Password for user '{UserModel.Username}' has been reset to: {newPassword}";
                    return RedirectToPage("Users");
                }
                else
                {
                    TempData["ErrorMessage"] = error ?? "Failed to reset password.";
                    return RedirectToPage("Users");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting password");
                TempData["ErrorMessage"] = "Error resetting password. Please try again.";
                return RedirectToPage("Users");
            }
        }
    }
}