namespace WebsiteMonitor.Models
{
    public class AppSettings
    {
        public string AdminUsername { get; set; } = "admin";
        public string AdminPassword { get; set; } = "!$3cur3";
        public int SessionTimeoutMinutes { get; set; } = 30;
        public string CookieName { get; set; } = "WebsiteMonitor.Auth";
        
        // Monitoring settings
        public int DefaultCheckIntervalMinutes { get; set; } = 5;
        public int RequestTimeoutSeconds { get; set; } = 30;
        public int MaxConcurrentChecks { get; set; } = 5;
        public int MaxRetryAttempts { get; set; } = 3;
        public int RetryDelaySeconds { get; set; } = 5;
        public int NotificationCooldownMinutes { get; set; } = 15;
    }
}