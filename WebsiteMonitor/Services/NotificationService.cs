using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using Microsoft.Extensions.Options;
using WebsiteMonitor.Models;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Service for sending email notifications using SMTP
    /// </summary>
    public class NotificationService : INotificationService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<NotificationService> _logger;
        private readonly TimeSpan _notificationCooldown;
        private readonly Dictionary<string, DateTime> _lastNotificationTimes = new();

        /// <summary>
        /// Initializes a new instance of the NotificationService class
        /// </summary>
        /// <param name="configuration">The application configuration</param>
        /// <param name="logger">The logger instance</param>
        /// <param name="appSettings">The application settings</param>
        public NotificationService(
            IConfiguration configuration,
            ILogger<NotificationService> logger,
            IOptions<AppSettings> appSettings)
        {
            var cooldownMinutes = appSettings.Value.NotificationCooldownMinutes;
            _notificationCooldown = TimeSpan.FromMinutes(cooldownMinutes);
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// Sends a notification email when a website goes down
        /// </summary>
        /// <param name="websiteName">The name of the website</param>
        /// <param name="websiteUrl">The URL of the website</param>
        /// <param name="errorMessage">The error message describing why the website is down</param>
        /// <returns>A task representing the asynchronous operation</returns>
        public async Task SendWebsiteDownNotificationAsync(string websiteName, string websiteUrl, string errorMessage)
        {
            // Rate limiting per website: don't send notifications too frequently for the same website
            if (_lastNotificationTimes.TryGetValue(websiteName, out var lastTime) && 
                DateTime.UtcNow - lastTime < _notificationCooldown)
            {
                _logger.LogInformation("Skipping notification for {WebsiteName} due to rate limiting", websiteName);
                return;
            }

            try
            {
                var smtpSettings = _configuration.GetSection("SmtpSettings");
                var host = smtpSettings["Host"];
                var port = int.Parse(smtpSettings["Port"] ?? "587");
                var userName = smtpSettings["Username"];
                var password = smtpSettings["Password"];
                var fromEmail = smtpSettings["FromEmail"];
                var fromName = smtpSettings["FromName"];
                var enableSsl = bool.Parse(smtpSettings["EnableSsl"] ?? "true");
                var adminEmail = smtpSettings["AdminEmail"] ?? userName; // Fallback to userName if AdminEmail not set

                if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(password))
                {
                    _logger.LogWarning("SMTP settings not configured properly");
                    return;
                }

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(fromName, fromEmail));
                message.To.Add(new MailboxAddress("Admin", adminEmail)); // Send to admin email
                message.Subject = $"ALERT: Website {websiteName} is DOWN";

                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = $@"
                    <h2>Website Monitoring Alert</h2>
                    <p><strong>Website:</strong> {websiteName}</p>
                    <p><strong>URL:</strong> <a href='{websiteUrl}'>{websiteUrl}</a></p>
                    <p><strong>Status:</strong> <span style='color: red; font-weight: bold;'>DOWN</span></p>
                    <p><strong>Error Message:</strong> {errorMessage}</p>
                    <p><strong>Time:</strong> {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>
                    <hr>
                    <p>This is an automated notification from Website Monitor.</p>"
                };

                message.Body = bodyBuilder.ToMessageBody();

                using var client = new SmtpClient();
                
                // Determine SSL/TLS options based on configuration
                var secureSocketOptions = enableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None;
                
                await client.ConnectAsync(host, port, secureSocketOptions);
                await client.AuthenticateAsync(userName, password);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _lastNotificationTimes[websiteName] = DateTime.UtcNow;
                _logger.LogInformation("Website down notification sent successfully to {AdminEmail} for website {WebsiteName}", adminEmail, websiteName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send notification email for website {WebsiteName}", websiteName);
            }
        }

        /// <summary>
        /// Sends a test email to verify SMTP configuration
        /// </summary>
        /// <param name="toEmail">The email address to send the test email to</param>
        /// <returns>A task representing the asynchronous operation</returns>
        public async Task SendTestEmailAsync(string toEmail)
        {
            try
            {
                var smtpSettings = _configuration.GetSection("SmtpSettings");
                var host = smtpSettings["Host"];
                var port = int.Parse(smtpSettings["Port"] ?? "587");
                var userName = smtpSettings["Username"];
                var password = smtpSettings["Password"];
                var fromEmail = smtpSettings["FromEmail"];
                var fromName = smtpSettings["FromName"];
                var enableSsl = bool.Parse(smtpSettings["EnableSsl"] ?? "true");

                if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(password))
                {
                    throw new InvalidOperationException("SMTP settings not configured properly");
                }

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(fromName, fromEmail));
                message.To.Add(new MailboxAddress("Test Recipient", toEmail));
                message.Subject = "Test Email from Website Monitor";

                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = $@"
                    <h2>Test Email</h2>
                    <p>This is a test email from the Website Monitor application.</p>
                    <p>If you're receiving this, email notifications are working correctly!</p>
                    <p><strong>Time:</strong> {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>"
                };

                message.Body = bodyBuilder.ToMessageBody();

                using var client = new SmtpClient();
                
                // Determine SSL/TLS options based on configuration
                var secureSocketOptions = enableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None;
                
                await client.ConnectAsync(host, port, secureSocketOptions);
                await client.AuthenticateAsync(userName, password);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Test email sent successfully to {ToEmail}", toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send test email");
                throw;
            }
        }
    }
}