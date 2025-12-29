using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WebsiteMonitor.Data;
using WebsiteMonitor.Models;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Background service for monitoring websites at configured intervals
    /// </summary>
    public class WebsiteMonitoringService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<WebsiteMonitoringService> _logger;
        private readonly AppSettings _appSettings;
        private readonly PeriodicTimer _timer = new(TimeSpan.FromMinutes(1)); // Check every minute

        public WebsiteMonitoringService(
            IServiceProvider serviceProvider,
            ILogger<WebsiteMonitoringService> logger,
            IOptions<AppSettings> appSettings)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _appSettings = appSettings.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Website Monitoring Service started");

            while (await _timer.WaitForNextTickAsync(stoppingToken) && !stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckWebsitesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in website monitoring service");
                }
            }

            _logger.LogInformation("Website Monitoring Service stopped");
        }

        private async Task CheckWebsitesAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var httpCheckerService = scope.ServiceProvider.GetRequiredService<IHttpCheckerService>();
            var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

            var now = DateTime.UtcNow;

            // Get all active websites
            var websitesToCheck = await dbContext.Websites
                .Where(w => w.IsActive)
                .ToListAsync(cancellationToken);

            _logger.LogDebug("Found {Count} active websites to check", websitesToCheck.Count);

            // Process websites in parallel with limited concurrency
            var semaphore = new SemaphoreSlim(_appSettings.MaxConcurrentChecks);
            var tasks = new List<Task>();

            foreach (var website in websitesToCheck)
            {
                // Check if enough time has passed since last check
                if (!website.LastCheckedAt.HasValue || 
                    (now - website.LastCheckedAt.Value).TotalMinutes >= website.CheckIntervalMinutes)
                {
                    tasks.Add(ProcessWebsiteWithRetryAsync(website, dbContext, httpCheckerService, notificationService, semaphore, cancellationToken));
                }
                else
                {
                    _logger.LogDebug("Skipping website {WebsiteName}, not due for check yet (interval: {Interval}min)", 
                        website.Name, website.CheckIntervalMinutes);
                }
            }

            await Task.WhenAll(tasks);
        }

        private async Task ProcessWebsiteWithRetryAsync(
            Website website, 
            ApplicationDbContext dbContext, 
            IHttpCheckerService httpCheckerService,
            INotificationService notificationService,
            SemaphoreSlim semaphore,
            CancellationToken cancellationToken)
        {
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                _logger.LogInformation("Checking website {WebsiteName} ({Url})", website.Name, website.Url);
                
                // Perform the HTTP check with retry logic
                var check = await PerformCheckWithRetryAsync(website, httpCheckerService, cancellationToken);
                
                // Update website status
                website.LastCheckedAt = check.CheckedAt;
                website.LastCheckStatus = check.Status;
                website.LastResponseTimeMs = check.ResponseTimeMs;
                
                // Mark website as modified and save changes
                dbContext.Entry(website).State = EntityState.Modified;
                
                // Save the check result
                dbContext.WebsiteChecks.Add(check);
                await dbContext.SaveChangesAsync(cancellationToken);
                
                // Check if we need to send a notification
                await CheckAndSendNotificationAsync(website, check, notificationService, dbContext, cancellationToken);
                
                _logger.LogInformation("Completed check for {WebsiteName}: {Status} ({ResponseTime}ms)", 
                    website.Name, check.Status, check.ResponseTimeMs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing website {WebsiteName}", website.Name);
            }
            finally
            {
                semaphore.Release();
            }
        }

        private async Task<WebsiteCheck> PerformCheckWithRetryAsync(
            Website website, 
            IHttpCheckerService httpCheckerService,
            CancellationToken cancellationToken)
        {
            var maxRetries = _appSettings.MaxRetryAttempts;
            var retryDelaySeconds = _appSettings.RetryDelaySeconds;
            
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    return await httpCheckerService.CheckWebsiteAsync(website, cancellationToken);
                }
                catch (Exception ex) when (attempt < maxRetries)
                {
                    _logger.LogWarning(ex, "Attempt {Attempt} failed for website {WebsiteName}, retrying in {Delay}s", 
                        attempt, website.Name, retryDelaySeconds);
                    
                    await Task.Delay(TimeSpan.FromSeconds(retryDelaySeconds), cancellationToken);
                }
            }
            
            // If all retries failed, create a failed check result
            return new WebsiteCheck
            {
                WebsiteId = website.Id,
                CheckedAt = DateTime.UtcNow,
                Success = false,
                Status = "Down",
                ErrorMessage = $"All {maxRetries} retry attempts failed",
                ResponseTimeMs = 0
            };
        }

        private async Task CheckAndSendNotificationAsync(
            Website website, 
            WebsiteCheck currentCheck,
            INotificationService notificationService,
            ApplicationDbContext dbContext,
            CancellationToken cancellationToken)
        {
            // Get the previous check for this website
            var previousCheck = await dbContext.WebsiteChecks
                .Where(c => c.WebsiteId == website.Id)
                .OrderByDescending(c => c.CheckedAt)
                .Skip(1) // Skip the current check we just added
                .FirstOrDefaultAsync(cancellationToken);

            // Send notification if website status changed from Up to Down
            if (currentCheck.Status == "Down" && (previousCheck == null || previousCheck.Status == "Up"))
            {
                _logger.LogWarning("Website {WebsiteName} is down! Sending notification.", website.Name);
                
                await notificationService.SendWebsiteDownNotificationAsync(
                    website.Name,
                    website.Url,
                    currentCheck.ErrorMessage ?? "Unknown error");
            }
            // Optional: Send notification when website comes back up
            else if (currentCheck.Status == "Up" && previousCheck != null && previousCheck.Status == "Down")
            {
                _logger.LogInformation("Website {WebsiteName} is back up!", website.Name);
                // You could add a notification for when sites come back up if desired
            }
        }

        public override void Dispose()
        {
            _timer.Dispose();
            base.Dispose();
        }
    }
}