using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebsiteMonitor.Data;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Websites
{
    /// <summary>
    /// Page model for the Websites index page
    /// 
    /// This page displays a list of websites that the current user has permission to view.
    /// Admin users see all websites, while regular users only see websites they created.
    /// </summary>
    public class IndexModel : PageModel
    {
        private readonly IWebsiteService _websiteService;
        private readonly IAuthService _authService;
        private readonly ILogger<IndexModel> _logger;

        /// <summary>
        /// Initializes a new instance of the IndexModel class
        /// </summary>
        /// <param name="websiteService">Website service for business logic</param>
        /// <param name="authService">Authentication service for user management</param>
        /// <param name="logger">Logger for error tracking</param>
        public IndexModel(IWebsiteService websiteService, IAuthService authService, ILogger<IndexModel> logger)
        {
            _websiteService = websiteService;
            _authService = authService;
            _logger = logger;
        }

        /// <summary>
        /// Gets or sets the list of websites to display
        /// </summary>
        public List<Website> Websites { get; set; } = new();

        /// <summary>
        /// Handles GET requests to the websites index page
        /// 
        /// This method:
        /// 1. Gets the current authenticated user
        /// 2. Retrieves websites based on user role (Admin sees all, User sees only their own)
        /// 3. Displays the websites in a table with status indicators
        /// </summary>
        /// <returns>A task representing the asynchronous operation</returns>
        public async Task OnGetAsync()
        {
            try
            {
                var currentUser = await _authService.GetCurrentUserAsync(User);
                if (currentUser == null)
                    return;

                // Get websites based on user role
                Websites = await _websiteService.GetWebsitesForUserAsync(currentUser.Id, currentUser.Role);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading websites");
                TempData["Error"] = "Error loading websites. Please try again.";
            }
        }

        /// <summary>
        /// Handles POST requests to delete a website
        /// 
        /// This method:
        /// 1. Verifies the current user is authenticated
        /// 2. Checks if the website exists
        /// 3. Validates user permissions (Admin can delete any, User can only delete their own)
        /// 4. Deletes the website if authorized
        /// 5. Handles HTMX requests for partial page updates
        /// </summary>
        /// <param name="id">The ID of the website to delete</param>
        /// <returns>
        /// - Redirect to login if not authenticated
        /// - Partial view for HTMX requests
        /// - Redirect to index page with success/error message
        /// </returns>
        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            try
            {
                var currentUser = await _authService.GetCurrentUserAsync(User);
                if (currentUser == null)
                {
                    return RedirectToPage("/Account/Login");
                }

                // Check if user has permission to delete this website
                var website = await _websiteService.GetWebsiteByIdAsync(id);
                if (website == null)
                {
                    TempData["Error"] = "Website not found.";
                    return RedirectToPage();
                }

                // Permission check: Admin can delete any, User can only delete their own
                if (currentUser.Role != "Admin" && website.UserId != currentUser.Id)
                {
                    TempData["Error"] = "You don't have permission to delete this website.";
                    return RedirectToPage();
                }

                var success = await _websiteService.DeleteWebsiteAsync(id);
                
                // If it's an HTMX request, return partial content for dynamic update
                if (Request.Headers["HX-Request"] == "true")
                {
                    return await GetPartialViewAsync();
                }
                
                if (success)
                {
                    TempData["Success"] = $"Website '{website.Name}' deleted successfully.";
                }
                else
                {
                    TempData["Error"] = "Failed to delete website.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting website");
                TempData["Error"] = "Error deleting website. Please try again.";
            }

            return RedirectToPage();
        }
        
        /// <summary>
        /// Gets a partial view of the websites table for HTMX updates
        /// </summary>
        /// <returns>A partial view containing the updated websites table</returns>
        private async Task<PartialViewResult> GetPartialViewAsync()
        {
            var currentUser = await _authService.GetCurrentUserAsync(User);
            if (currentUser == null)
            {
                return Partial("_Error", "User not found");
            }

            // Reload websites after deletion
            Websites = await _websiteService.GetWebsitesForUserAsync(currentUser.Id, currentUser.Role);
                
            return Partial("_WebsitesTable", this);
        }
    }
}