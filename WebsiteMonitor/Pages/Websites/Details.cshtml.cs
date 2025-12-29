using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Websites
{
    public class DetailsModel : PageModel
    {
        private readonly IWebsiteService _websiteService;
        private readonly IAuthService _authService;
        private readonly ILogger<DetailsModel> _logger;

        public DetailsModel(IWebsiteService websiteService, IAuthService authService, ILogger<DetailsModel> logger)
        {
            _websiteService = websiteService;
            _authService = authService;
            _logger = logger;
        }

        public Website Website { get; set; } = new();
        public List<WebsiteCheck> RecentChecks { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            try
            {
                var currentUser = await _authService.GetCurrentUserAsync(User);
                if (currentUser == null)
                {
                    return RedirectToPage("/Account/Login");
                }

                var website = await _websiteService.GetWebsiteByIdAsync(id);
                if (website == null)
                {
                    TempData["Error"] = "Website not found.";
                    return RedirectToPage("Index");
                }

                // Check if user has permission to view this website
                if (currentUser.Role != "Admin" && website.UserId != currentUser.Id)
                {
                    TempData["Error"] = "You don't have permission to view this website.";
                    return RedirectToPage("Index");
                }

                Website = website;
                RecentChecks = await _websiteService.GetWebsiteChecksAsync(id, 10);
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading website details");
                TempData["Error"] = "Error loading website details. Please try again.";
                return RedirectToPage("Index");
            }
        }
    }
}