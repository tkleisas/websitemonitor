using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Account
{
    [IgnoreAntiforgeryToken]
    public class LoginModel : PageModel
    {
        private const string CookieAuthScheme = "CookieAuth";
        
        private readonly IAuthService _authService;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(IAuthService authService, ILogger<LoginModel> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Username is required")]
            [Display(Name = "Username")]
            public string Username { get; set; } = string.Empty;

            [Required(ErrorMessage = "Password is required")]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "Remember me")]
            public bool RememberMe { get; set; }
        }

        public IActionResult OnGet(string? returnUrl = null)
        {
            // If user is already authenticated, redirect to home
            if (User.Identity?.IsAuthenticated == true)
            {
                return LocalRedirect("~/");
            }
            
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            ReturnUrl = returnUrl;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                ReturnUrl = returnUrl;
                return Page();
            }

            try
            {
                // Authenticate user
                var user = await _authService.AuthenticateAsync(Input.Username, Input.Password);
                
                if (user == null)
                {
                    ModelState.AddModelError(string.Empty, "Invalid username or password");
                    _logger.LogWarning("Failed login attempt for username: {Username}", Input.Username);
                    ReturnUrl = returnUrl;
                    return Page();
                }

                // Create claims identity
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.Role, user.Role),
                    new Claim("Email", user.Email ?? string.Empty)
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthScheme);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = Input.RememberMe,
                    ExpiresUtc = Input.RememberMe 
                        ? DateTimeOffset.UtcNow.AddDays(30) 
                        : DateTimeOffset.UtcNow.AddHours(12),
                    AllowRefresh = true
                };

                // Sign in the user
                await HttpContext.SignInAsync(
                    CookieAuthScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                _logger.LogInformation("User '{Username}' logged in successfully", user.Username);

                // Redirect to home page using ~/ which respects PathBase correctly
                return LocalRedirect("~/");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login for username: {Username}", Input.Username);
                ModelState.AddModelError(string.Empty, "An error occurred during login. Please try again.");
                ReturnUrl = returnUrl;
                return Page();
            }
        }

        public async Task<IActionResult> OnPostLogoutAsync()
        {
            try
            {
                await HttpContext.SignOutAsync(CookieAuthScheme);
                _logger.LogInformation("User logged out");
                return LocalRedirect("~/Account/Login");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout");
                return LocalRedirect("~/");
            }
        }
    }
}