using Microsoft.EntityFrameworkCore;
using WebsiteMonitor.Data;
using WebsiteMonitor.Models;

namespace WebsiteMonitor.Services
{
    public class WebsiteService : IWebsiteService
    {
        private readonly ApplicationDbContext _context;

        public WebsiteService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Website?> GetWebsiteByIdAsync(int id)
        {
            return await _context.Websites
                .Include(w => w.User)
                .Include(w => w.Checks.OrderByDescending(c => c.CheckedAt).Take(10))
                .FirstOrDefaultAsync(w => w.Id == id);
        }

        public async Task<List<Website>> GetWebsitesByUserIdAsync(int userId)
        {
            return await _context.Websites
                .Where(w => w.UserId == userId)
                .Include(w => w.Checks.OrderByDescending(c => c.CheckedAt).Take(5))
                .OrderBy(w => w.Name)
                .ToListAsync();
        }

        public async Task<List<Website>> GetAllWebsitesAsync()
        {
            return await _context.Websites
                .Include(w => w.User)
                .Include(w => w.Checks.OrderByDescending(c => c.CheckedAt).Take(5))
                .OrderBy(w => w.Name)
                .ToListAsync();
        }

        public async Task<List<Website>> GetWebsitesForUserAsync(int userId, string userRole)
        {
            if (userRole == "Admin")
            {
                return await GetAllWebsitesAsync();
            }
            else
            {
                return await GetWebsitesByUserIdAsync(userId);
            }
        }

        public async Task<bool> CreateWebsiteAsync(Website website)
        {
            website.CreatedAt = DateTime.UtcNow;
            website.LastCheckStatus = "Unknown";
            
            _context.Websites.Add(website);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateWebsiteAsync(Website website)
        {
            var existingWebsite = await _context.Websites.FindAsync(website.Id);
            if (existingWebsite == null)
                return false;

            existingWebsite.Name = website.Name;
            existingWebsite.Url = website.Url;
            existingWebsite.Method = website.Method;
            existingWebsite.Headers = website.Headers;
            existingWebsite.CheckIntervalMinutes = website.CheckIntervalMinutes;
            existingWebsite.IsActive = website.IsActive;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteWebsiteAsync(int id)
        {
            var website = await _context.Websites.FindAsync(id);
            if (website == null)
                return false;

            _context.Websites.Remove(website);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task UpdateWebsiteStatusAsync(int websiteId, string status, long? responseTimeMs)
        {
            var website = await _context.Websites.FindAsync(websiteId);
            if (website != null)
            {
                website.LastCheckedAt = DateTime.UtcNow;
                website.LastCheckStatus = status;
                website.LastResponseTimeMs = responseTimeMs;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<WebsiteCheck>> GetWebsiteChecksAsync(int websiteId, int limit = 100)
        {
            return await _context.WebsiteChecks
                .Where(c => c.WebsiteId == websiteId)
                .OrderByDescending(c => c.CheckedAt)
                .Take(limit)
                .ToListAsync();
        }
    }
}