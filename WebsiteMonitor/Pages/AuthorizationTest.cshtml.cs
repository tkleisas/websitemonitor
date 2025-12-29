using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebsiteMonitor.Filters;
using WebsiteMonitor.Extensions;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages
{
    [RequireAuthenticated]
    public class AuthorizationTestModel : PageModel
    {
        private readonly IAuthorizationService _authorizationService;
        private readonly IAuthService _authService;
        private readonly ILogger<AuthorizationTestModel> _logger;

        public AuthorizationTestModel(
            IAuthorizationService authorizationService,
            IAuthService authService,
            ILogger<AuthorizationTestModel> logger)
        {
            _authorizationService = authorizationService;
            _authService = authService;
            _logger = logger;
        }

        public string? CurrentUsername { get; set; }
        public string? CurrentRole { get; set; }
        public int? CurrentUserId { get; set; }
        public bool IsAuthenticated { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsUser { get; set; }
        public bool CanAccessAdminPanel { get; set; }
        public List<string> AvailableRoles { get; set; } = new();

        public async Task OnGetAsync()
        {
            try
            {
                // Get current user information
                var currentUser = await _authService.GetCurrentUserAsync(User);
                
                CurrentUsername = User.GetUsername();
                CurrentRole = User.GetRole();
                CurrentUserId = User.GetUserId();
                IsAuthenticated = User.IsAuthenticated();
                IsAdmin = User.IsAdmin();
                IsUser = User.IsUser();
                
                // Check if user can access admin panel
                CanAccessAdminPanel = IsAdmin;
                
                // Get available roles
                AvailableRoles = _authorizationService.GetValidRoles();

                _logger.LogInformation("User {Username} accessed authorization test page", CurrentUsername);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading authorization test page");
                ModelState.AddModelError(string.Empty, "Error loading authorization information. Please try again.");
            }
        }
    }
}