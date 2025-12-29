using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using WebsiteMonitor.Extensions;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Account
{
    public class ChangePasswordModel : PageModel
    {
        private readonly IAuthService _authService;
        private readonly ILogger<ChangePasswordModel> _logger;

        public ChangePasswordModel(
            IAuthService authService,
            ILogger<ChangePasswordModel> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Current password is required")]
            [DataType(DataType.Password)]
            [Display(Name = "Current Password")]
            public string CurrentPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "New password is required")]
            [DataType(DataType.Password)]
            [Display(Name = "New Password")]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 8)]
            public string NewPassword { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Confirm New Password")]
            [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                var currentUser = await _authService.GetCurrentUserAsync(User);
                if (currentUser == null)
                {
                    ErrorMessage = "User not found. Please log in again.";
                    return RedirectToPage("/Account/Login");
                }

                var result = await _authService.ChangePasswordAsync(
                    currentUser.Id, 
                    Input.CurrentPassword, 
                    Input.NewPassword);

                if (result.Success)
                {
                    SuccessMessage = "Your password has been changed successfully.";
                    _logger.LogInformation("User changed password successfully");
                    return RedirectToPage();
                }
                else
                {
                    ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Failed to change password.");
                    _logger.LogWarning("Failed to change password: {Error}", result.ErrorMessage);
                    return Page();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password");
                ModelState.AddModelError(string.Empty, "An error occurred while changing your password. Please try again.");
                return Page();
            }
        }
    }
}