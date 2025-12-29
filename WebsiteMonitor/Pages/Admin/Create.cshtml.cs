using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using WebsiteMonitor.Filters;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Admin
{
    [RequireAdmin]
    public class CreateModel : PageModel
    {
        private readonly IUserService _userService;
        private readonly ILogger<CreateModel> _logger;

        public CreateModel(IUserService userService, ILogger<CreateModel> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        [BindProperty]
        public CreateUserModel NewUser { get; set; } = new();

        public class CreateUserModel
        {
            [Required]
            [StringLength(100)]
            [Display(Name = "Username")]
            public string Username { get; set; } = string.Empty;

            [EmailAddress]
            [StringLength(200)]
            [Display(Name = "Email (Optional)")]
            public string? Email { get; set; }

            [Required]
            [StringLength(50, MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [Required]
            [Compare("Password", ErrorMessage = "Passwords do not match.")]
            [DataType(DataType.Password)]
            [Display(Name = "Confirm Password")]
            public string ConfirmPassword { get; set; } = string.Empty;

            [Required]
            [Display(Name = "Role")]
            public string Role { get; set; } = "User";

            [Display(Name = "Active")]
            public bool IsActive { get; set; } = true;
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
                var user = new User
                {
                    Username = NewUser.Username,
                    Email = NewUser.Email,
                    Role = NewUser.Role,
                    IsActive = NewUser.IsActive
                };

                var (success, error) = await _userService.CreateUserAsync(user, NewUser.Password);
                
                if (success)
                {
                    TempData["SuccessMessage"] = $"User '{NewUser.Username}' created successfully.";
                    return RedirectToPage("Users");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, error ?? "Failed to create user. Username may already exist.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user");
                ModelState.AddModelError(string.Empty, "Error creating user. Please try again.");
            }

            return Page();
        }
    }
}