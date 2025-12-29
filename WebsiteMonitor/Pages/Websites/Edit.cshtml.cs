using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Websites
{
    public class EditModel : PageModel
    {
        private readonly IWebsiteService _websiteService;
        private readonly IAuthService _authService;
        private readonly ILogger<EditModel> _logger;

        public EditModel(IWebsiteService websiteService, IAuthService authService, ILogger<EditModel> logger)
        {
            _websiteService = websiteService;
            _authService = authService;
            _logger = logger;
        }

        [BindProperty]
        public Website Website { get; set; } = new();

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

                // Check if user has permission to edit this website
                if (currentUser.Role != "Admin" && website.UserId != currentUser.Id)
                {
                    TempData["Error"] = "You don't have permission to edit this website.";
                    return RedirectToPage("Index");
                }

                Website = website;
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading website for editing");
                TempData["Error"] = "Error loading website. Please try again.";
                return RedirectToPage("Index");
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
                var currentUser = await _authService.GetCurrentUserAsync(User);
                if (currentUser == null)
                {
                    return RedirectToPage("/Account/Login");
                }

                // Verify the website exists and user has permission
                var existingWebsite = await _websiteService.GetWebsiteByIdAsync(Website.Id);
                if (existingWebsite == null)
                {
                    TempData["Error"] = "Website not found.";
                    return RedirectToPage("Index");
                }

                if (currentUser.Role != "Admin" && existingWebsite.UserId != currentUser.Id)
                {
                    TempData["Error"] = "You don't have permission to edit this website.";
                    return RedirectToPage("Index");
                }

                // Preserve some fields that shouldn't be changed
                Website.UserId = existingWebsite.UserId;
                Website.CreatedAt = existingWebsite.CreatedAt;
                Website.LastCheckedAt = existingWebsite.LastCheckedAt;
                Website.LastCheckStatus = existingWebsite.LastCheckStatus;
                Website.LastResponseTimeMs = existingWebsite.LastResponseTimeMs;

                var success = await _websiteService.UpdateWebsiteAsync(Website);
                if (success)
                {
                    TempData["Success"] = $"Website '{Website.Name}' updated successfully.";
                    return RedirectToPage("Index");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Failed to update website. Please try again.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating website");
                ModelState.AddModelError(string.Empty, "Error updating website. Please try again.");
            }

            return Page();
        }
    }
}