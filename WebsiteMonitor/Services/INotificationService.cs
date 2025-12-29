namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Interface for sending email notifications
    /// </summary>
    public interface INotificationService
    {
        /// <summary>
        /// Sends a notification email when a website goes down
        /// </summary>
        /// <param name="websiteName">The name of the website</param>
        /// <param name="websiteUrl">The URL of the website</param>
        /// <param name="errorMessage">The error message describing why the website is down</param>
        /// <returns>A task representing the asynchronous operation</returns>
        Task SendWebsiteDownNotificationAsync(string websiteName, string websiteUrl, string errorMessage);

        /// <summary>
        /// Sends a test email to verify SMTP configuration
        /// </summary>
        /// <param name="toEmail">The email address to send the test email to</param>
        /// <returns>A task representing the asynchronous operation</returns>
        Task SendTestEmailAsync(string toEmail);
    }
}