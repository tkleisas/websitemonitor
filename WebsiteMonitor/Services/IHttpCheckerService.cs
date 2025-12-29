using WebsiteMonitor.Models;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Interface for HTTP checking service
    /// </summary>
    public interface IHttpCheckerService
    {
        /// <summary>
        /// Performs an HTTP check on a website
        /// </summary>
        /// <param name="website">The website to check</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>A WebsiteCheck object with the results</returns>
        Task<WebsiteCheck> CheckWebsiteAsync(Website website, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Performs a quick health check to verify the service is working
        /// </summary>
        /// <param name="url">URL to check</param>
        /// <param name="timeoutSeconds">Timeout in seconds</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>True if the URL is accessible, false otherwise</returns>
        Task<bool> QuickHealthCheckAsync(string url, int timeoutSeconds = 10, CancellationToken cancellationToken = default);
    }
}