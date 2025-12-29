using WebsiteMonitor.Models;

namespace WebsiteMonitor.Services
{
    public interface IWebsiteService
    {
        Task<Website?> GetWebsiteByIdAsync(int id);
        Task<List<Website>> GetWebsitesByUserIdAsync(int userId);
        Task<List<Website>> GetAllWebsitesAsync();
        Task<bool> CreateWebsiteAsync(Website website);
        Task<bool> UpdateWebsiteAsync(Website website);
        Task<bool> DeleteWebsiteAsync(int id);
        
        /// <summary>
        /// Gets websites based on user role and ID.
        /// </summary>
        /// <param name="userId">The user ID.</param>
        /// <param name="userRole">The user role.</param>
        /// <returns>List of websites the user has access to.</returns>
        Task<List<Website>> GetWebsitesForUserAsync(int userId, string userRole);
        Task UpdateWebsiteStatusAsync(int websiteId, string status, long? responseTimeMs);
        Task<List<WebsiteCheck>> GetWebsiteChecksAsync(int websiteId, int limit = 100);
    }
}