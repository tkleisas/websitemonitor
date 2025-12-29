using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebsiteMonitor.Data;
using WebsiteMonitor.Filters;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Pages.Admin
{
    [RequireAdmin]
    public class TestMonitoringModel : PageModel
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IHttpCheckerService _httpCheckerService;
        private readonly ILogger<TestMonitoringModel> _logger;

        public List<Website> Websites { get; set; } = new();
        public List<WebsiteCheck> RecentChecks { get; set; } = new();
        
        [TempData]
        public string? StatusMessage { get; set; }

        public TestMonitoringModel(
            ApplicationDbContext dbContext,
            IHttpCheckerService httpCheckerService,
            ILogger<TestMonitoringModel> logger)
        {
            _dbContext = dbContext;
            _httpCheckerService = httpCheckerService;
            _logger = logger;
        }

        public async Task OnGetAsync()
        {
            await LoadDataAsync();
        }

        public async Task<IActionResult> OnPostCheckAllAsync()
        {
            try
            {
                var websites = await _dbContext.Websites
                    .Where(w => w.IsActive)
                    .ToListAsync();

                var tasks = new List<Task>();
                foreach (var website in websites)
                {
                    tasks.Add(CheckWebsiteAsync(website));
                }

                await Task.WhenAll(tasks);
                
                StatusMessage = $"Success: Checked {websites.Count} websites.";
                _logger.LogInformation("Manually checked {Count} websites", websites.Count);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: Failed to check websites. {ex.Message}";
                _logger.LogError(ex, "Failed to manually check websites");
            }

            await LoadDataAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostCheckSingleAsync(int id)
        {
            try
            {
                var website = await _dbContext.Websites.FindAsync(id);
                if (website == null)
                {
                    StatusMessage = "Error: Website not found.";
                    return Page();
                }

                await CheckWebsiteAsync(website);
                
                StatusMessage = $"Success: Checked website '{website.Name}'.";
                _logger.LogInformation("Manually checked website {WebsiteName}", website.Name);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: Failed to check website. {ex.Message}";
                _logger.LogError(ex, "Failed to manually check website");
            }

            await LoadDataAsync();
            return Page();
        }

        private async Task CheckWebsiteAsync(Website website)
        {
            var check = await _httpCheckerService.CheckWebsiteAsync(website);
            
            // Update website status
            website.LastCheckedAt = check.CheckedAt;
            website.LastCheckStatus = check.Status;
            website.LastResponseTimeMs = check.ResponseTimeMs;
            
            // Save the check result
            _dbContext.WebsiteChecks.Add(check);
            await _dbContext.SaveChangesAsync();
        }

        private async Task LoadDataAsync()
        {
            Websites = await _dbContext.Websites
                .Include(w => w.User)
                .OrderBy(w => w.Name)
                .ToListAsync();

            RecentChecks = await _dbContext.WebsiteChecks
                .Include(c => c.Website)
                .OrderByDescending(c => c.CheckedAt)
                .Take(20)
                .ToListAsync();
        }
    }
}