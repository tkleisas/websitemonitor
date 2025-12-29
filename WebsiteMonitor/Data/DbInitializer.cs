using Microsoft.EntityFrameworkCore;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;

namespace WebsiteMonitor.Data
{
    /// <summary>
    /// Database initializer that seeds the database with initial data
    /// </summary>
    public class DbInitializer
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;
        private readonly ILogger<DbInitializer> _logger;

        public DbInitializer(
            ApplicationDbContext context,
            IAuthService authService,
            ILogger<DbInitializer> logger)
        {
            _context = context;
            _authService = authService;
            _logger = logger;
        }

        /// <summary>
        /// Initializes the database by applying migrations and seeding initial data
        /// </summary>
        public async Task InitializeAsync()
        {
            try
            {
                // Apply any pending migrations
                await _context.Database.MigrateAsync();
                _logger.LogInformation("Database migrations applied successfully");

                // Seed initial data
                await SeedDefaultAdminAsync();
                await SeedSampleDataAsync();

                _logger.LogInformation("Database initialization completed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing database");
                throw;
            }
        }

        /// <summary>
        /// Seeds the default admin user
        /// </summary>
        private async Task SeedDefaultAdminAsync()
        {
            try
            {
                await _authService.InitializeDefaultAdminAsync();
                _logger.LogInformation("Default admin user seeded");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error seeding default admin user");
                throw;
            }
        }

        /// <summary>
        /// Seeds sample data for testing/demo purposes
        /// </summary>
        private async Task SeedSampleDataAsync()
        {
            try
            {
                // Check if we already have sample users
                var existingUsers = await _context.Users.ToListAsync();
                
                // Create sample regular user if it doesn't exist
                if (!existingUsers.Any(u => u.Username == "user1"))
                {
                    var sampleUser = new User
                    {
                        Username = "user1",
                        Email = "user1@example.com",
                        Role = "User",
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    var (success, error) = await _authService.CreateUserAsync(sampleUser, "Password123!");
                    if (success)
                    {
                        _logger.LogInformation("Sample user 'user1' created");
                    }
                    else
                    {
                        _logger.LogWarning("Failed to create sample user 'user1': {Error}", error);
                    }
                }

                // Create another sample user
                if (!existingUsers.Any(u => u.Username == "user2"))
                {
                    var sampleUser = new User
                    {
                        Username = "user2",
                        Email = "user2@example.com",
                        Role = "User",
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    var (success, error) = await _authService.CreateUserAsync(sampleUser, "Password123!");
                    if (success)
                    {
                        _logger.LogInformation("Sample user 'user2' created");
                    }
                    else
                    {
                        _logger.LogWarning("Failed to create sample user 'user2': {Error}", error);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error seeding sample data");
                // Don't throw here - sample data is not critical
            }
        }

        /// <summary>
        /// Static method to initialize the database using dependency injection
        /// </summary>
        public static async Task InitializeDatabaseAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var initializer = scope.ServiceProvider.GetRequiredService<DbInitializer>();
            await initializer.InitializeAsync();
        }
    }
}