using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using WebsiteMonitor.Services;
using WebsiteMonitor.Extensions;

namespace WebsiteMonitor.Pages.Account
{
    public class ProfileModel : PageModel
    {
        private readonly IAuthService _authService;
        private readonly ILogger<ProfileModel> _logger;

        public ProfileModel(
            IAuthService authService,
            ILogger<ProfileModel> logger)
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

        public Models.User? CurrentUser { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Username is required")]
            [StringLength(100, ErrorMessage = "Username must be between {2} and {1} characters.", MinimumLength = 3)]
            [Display(Name = "Username")]
            public string Username { get; set; } = string.Empty;

            [EmailAddress(ErrorMessage = "Please enter a valid email address")]
            [StringLength(200, ErrorMessage = "Email must be at most {1} characters.")]
            [Display(Name = "Email")]
            public string? Email { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var userId = User.GetUserId();
                if (userId == null)
                {
                    return RedirectToPage("/Account/Login");
                }

                CurrentUser = await _authService.GetUserByIdAsync(userId.Value);
                if (CurrentUser == null)
                {
                    return RedirectToPage("/Account/Login");
                }

                // Initialize the input model with current user data
                Input.Username = CurrentUser.Username;
                Input.Email = CurrentUser.Email;

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading user profile");
                ErrorMessage = "An error occurred while loading your profile.";
                return Page();
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return await OnGetAsync();
            }

            try
            {
                var userId = User.GetUserId();
                if (userId == null)
                {
                    return RedirectToPage("/Account/Login");
                }

                CurrentUser = await _authService.GetUserByIdAsync(userId.Value);
                if (CurrentUser == null)
                {
                    return RedirectToPage("/Account/Login");
                }

                // Update user properties
                CurrentUser.Username = Input.Username;
                CurrentUser.Email = Input.Email;

                var (success, error) = await _authService.UpdateUserAsync(CurrentUser);
                if (success)
                {
                    SuccessMessage = "Your profile has been updated successfully.";
                    _logger.LogInformation("User profile updated successfully for user ID {UserId}", userId);
                    return RedirectToPage();
                }
                else
                {
                    ErrorMessage = error ?? "Failed to update profile.";
                    _logger.LogWarning("Failed to update profile for user ID {UserId}: {Error}", userId, error);
                    return Page();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user profile");
                ErrorMessage = "An error occurred while updating your profile. Please try again.";
                return Page();
            }
        }
    }
}