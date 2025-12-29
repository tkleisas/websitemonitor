using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Websites
{
    public class CreateModel : PageModel
    {
        private readonly IWebsiteService _websiteService;
        private readonly IAuthService _authService;
        private readonly ILogger<CreateModel> _logger;

        public CreateModel(IWebsiteService websiteService, IAuthService authService, ILogger<CreateModel> logger)
        {
            _websiteService = websiteService;
            _authService = authService;
            _logger = logger;
        }

        [BindProperty]
        public Website Website { get; set; } = new();

        public async Task<IActionResult> OnGetAsync()
        {
            var currentUser = await _authService.GetCurrentUserAsync(User);
            if (currentUser == null)
            {
                return RedirectToPage("/Account/Login");
            }

            return Page();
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

                // Set the user ID for the website
                Website.UserId = currentUser.Id;

                var success = await _websiteService.CreateWebsiteAsync(Website);
                if (success)
                {
                    TempData["Success"] = $"Website '{Website.Name}' created successfully.";
                    return RedirectToPage("Index");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Failed to create website. Please try again.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating website");
                ModelState.AddModelError(string.Empty, "Error creating website. Please try again.");
            }

            return Page();
        }
    }
}