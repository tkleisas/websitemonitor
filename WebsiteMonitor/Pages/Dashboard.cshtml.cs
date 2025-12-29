using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using WebsiteMonitor.Data;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;
using System.Text.Json;

namespace WebsiteMonitor.Pages
{
    public class DashboardModel : PageModel
    {
        private readonly IWebsiteService _websiteService;
        private readonly IAuthService _authService;
        private readonly ILogger<DashboardModel> _logger;
        private readonly ApplicationDbContext _context;

        public DashboardModel(
            IWebsiteService websiteService,
            IAuthService authService,
            ILogger<DashboardModel> logger,
            ApplicationDbContext context)
        {
            _websiteService = websiteService;
            _authService = authService;
            _logger = logger;
            _context = context;
        }

        public List<Website> Websites { get; set; } = new();
        public DashboardStats Stats { get; set; } = new();
        public List<WebsiteCheck> RecentChecks { get; set; } = new();

        public class DashboardStats
        {
            public int TotalWebsites { get; set; }
            public int UpWebsites { get; set; }
            public int DownWebsites { get; set; }
            public int UnknownWebsites { get; set; }
            public double AverageResponseTime { get; set; }
            public double UptimePercentage { get; set; }
        }

        public async Task OnGetAsync()
        {
            try
            {
                var currentUser = await _authService.GetCurrentUserAsync(User);
                if (currentUser == null)
                {
                    return;
                }

                // Load websites based on user role using the new method
                Websites = await _websiteService.GetWebsitesForUserAsync(currentUser.Id, currentUser.Role);

                // Calculate dashboard statistics
                CalculateStats();

                // Load recent checks for charts
                await LoadRecentChecksAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard");
                TempData["Error"] = "Error loading dashboard. Please try again.";
            }
        }

        private void CalculateStats()
        {
            Stats.TotalWebsites = Websites.Count;
            Stats.UpWebsites = Websites.Count(w => w.LastCheckStatus == "Up");
            Stats.DownWebsites = Websites.Count(w => w.LastCheckStatus == "Down");
            Stats.UnknownWebsites = Websites.Count(w => 
                string.IsNullOrEmpty(w.LastCheckStatus) || w.LastCheckStatus == "Unknown");

            // Calculate average response time
            var websitesWithResponseTime = Websites
                .Where(w => w.LastResponseTimeMs.HasValue)
                .ToList();
            
            if (websitesWithResponseTime.Any())
            {
                Stats.AverageResponseTime = websitesWithResponseTime
                    .Average(w => w.LastResponseTimeMs!.Value);
            }

            // Calculate uptime percentage
            if (Stats.TotalWebsites > 0)
            {
                Stats.UptimePercentage = (double)Stats.UpWebsites / Stats.TotalWebsites * 100;
            }
        }

        private async Task LoadRecentChecksAsync()
        {
            try
            {
                // Get website IDs for the current user
                var websiteIds = Websites.Select(w => w.Id).ToList();
                
                if (websiteIds.Any())
                {
                    // Get recent checks for the last 24 hours
                    var cutoffTime = DateTime.UtcNow.AddHours(-24);
                    
                    RecentChecks = await _context.WebsiteChecks
                        .Where(c => websiteIds.Contains(c.WebsiteId) && c.CheckedAt >= cutoffTime)
                        .Include(c => c.Website)
                        .OrderByDescending(c => c.CheckedAt)
                        .Take(100)
                        .ToListAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading recent checks");
            }
        }

        // HTMX endpoint for refreshing dashboard stats
        public async Task<IActionResult> OnGetStatsPartialAsync()
        {
            try
            {
                var currentUser = await _authService.GetCurrentUserAsync(User);
                if (currentUser == null)
                {
                    return Content("<div class='notification is-danger'>Please login to view dashboard</div>");
                }

                // Load websites based on user role using the new method
                Websites = await _websiteService.GetWebsitesForUserAsync(currentUser.Id, currentUser.Role);

                // Calculate dashboard statistics
                CalculateStats();

                return Partial("_StatsPartial", Stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard stats");
                return Content("<div class='notification is-danger'>Error loading dashboard stats</div>");
            }
        }

        // HTMX endpoint for refreshing website list
        public async Task<IActionResult> OnGetWebsitesPartialAsync(string search)
        {
            try
            {
                var currentUser = await _authService.GetCurrentUserAsync(User);
                if (currentUser == null)
                {
                    return Content("<div class='notification is-danger'>Please login to view websites</div>");
                }

                // Load websites based on user role using the new method
                Websites = await _websiteService.GetWebsitesForUserAsync(currentUser.Id, currentUser.Role);

                // Apply search filter if provided
                if (!string.IsNullOrEmpty(search))
                {
                    Websites = Websites.Where(w => w.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                                   w.Url.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                return Partial("_WebsitesPartial", Websites);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading websites");
                return Content("<div class='notification is-danger'>Error loading websites</div>");
            }
        }

        // HTMX endpoint for getting chart data
        public async Task<IActionResult> OnGetChartDataAsync()
        {
            try
            {
                var currentUser = await _authService.GetCurrentUserAsync(User);
                if (currentUser == null)
                {
                    return new JsonResult(new { error = "Please login" });
                }

                // Load websites based on user role
                var websites = await _websiteService.GetWebsitesForUserAsync(currentUser.Id, currentUser.Role);

                var websiteIds = websites.Select(w => w.Id).ToList();
                
                if (!websiteIds.Any())
                {
                    return new JsonResult(new { 
                        statusData = new { labels = new string[0], datasets = new object[0] },
                        responseTimeData = new { labels = new string[0], datasets = new object[0] }
                    });
                }

                // Get checks for the last 7 days
                var cutoffTime = DateTime.UtcNow.AddDays(-7);
                
                var checks = await _context.WebsiteChecks
                    .Where(c => websiteIds.Contains(c.WebsiteId) && c.CheckedAt >= cutoffTime)
                    .Include(c => c.Website)
                    .OrderBy(c => c.CheckedAt)
                    .ToListAsync();

                // Prepare chart data
                var chartData = PrepareChartData(checks, websites);
                
                return new JsonResult(chartData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading chart data");
                return new JsonResult(new { error = "Error loading chart data" });
            }
        }

        private object PrepareChartData(List<WebsiteCheck> checks, List<Website> websites)
        {
            // Group checks by hour for the last 24 hours
            var last24Hours = Enumerable.Range(0, 24)
                .Select(i => DateTime.UtcNow.AddHours(-i).ToString("HH:00"))
                .Reverse()
                .ToList();

            var statusByHour = new Dictionary<string, int>();
            var responseTimeByHour = new Dictionary<string, double>();
            var responseTimeCountByHour = new Dictionary<string, int>();

            foreach (var hour in last24Hours)
            {
                statusByHour[hour] = 0;
                responseTimeByHour[hour] = 0;
                responseTimeCountByHour[hour] = 0;
            }

            // Process checks
            foreach (var check in checks.Where(c => c.CheckedAt >= DateTime.UtcNow.AddHours(-24)))
            {
                var hourKey = check.CheckedAt.ToString("HH:00");
                if (statusByHour.ContainsKey(hourKey))
                {
                    if (check.Status == "Up")
                    {
                        statusByHour[hourKey]++;
                    }
                    
                    if (check.ResponseTimeMs.HasValue)
                    {
                        // Accumulate response times for averaging
                        responseTimeByHour[hourKey] += check.ResponseTimeMs.Value;
                        responseTimeCountByHour[hourKey]++;
                    }
                }
            }

            // Calculate average response times
            foreach (var hour in last24Hours)
            {
                if (responseTimeCountByHour[hour] > 0)
                {
                    responseTimeByHour[hour] = responseTimeByHour[hour] / responseTimeCountByHour[hour];
                }
            }

            // Prepare datasets
            var statusData = new
            {
                labels = last24Hours,
                datasets = new[]
                {
                    new
                    {
                        label = "Up Checks",
                        data = last24Hours.Select(h => statusByHour[h]).ToArray(),
                        backgroundColor = "rgba(35, 209, 96, 0.5)",
                        borderColor = "rgba(35, 209, 96, 1)",
                        borderWidth = 1
                    }
                }
            };

            var responseTimeData = new
            {
                labels = last24Hours,
                datasets = new[]
                {
                    new
                    {
                        label = "Response Time (ms)",
                        data = last24Hours.Select(h => responseTimeByHour[h]).ToArray(),
                        backgroundColor = "rgba(50, 115, 220, 0.5)",
                        borderColor = "rgba(50, 115, 220, 1)",
                        borderWidth = 1
                    }
                }
            };

            // Website status distribution
            var statusDistribution = new
            {
                labels = new[] { "Up", "Down", "Unknown" },
                datasets = new[]
                {
                    new
                    {
                        data = new[] 
                        { 
                            websites.Count(w => w.LastCheckStatus == "Up"),
                            websites.Count(w => w.LastCheckStatus == "Down"),
                            websites.Count(w => string.IsNullOrEmpty(w.LastCheckStatus) || w.LastCheckStatus == "Unknown")
                        },
                        backgroundColor = new[] 
                        {
                            "rgba(35, 209, 96, 0.8)",
                            "rgba(255, 56, 96, 0.8)",
                            "rgba(255, 221, 87, 0.8)"
                        }
                    }
                }
            };

            return new
            {
                statusData,
                responseTimeData,
                statusDistribution
            };
        }
    }
}