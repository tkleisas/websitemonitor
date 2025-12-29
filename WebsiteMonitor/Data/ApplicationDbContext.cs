using Microsoft.EntityFrameworkCore;
using WebsiteMonitor.Models;

namespace WebsiteMonitor.Data
{
    /// <summary>
    /// The main database context for the WebsiteMonitor application.
    /// Manages all database operations and entity configurations.
    /// </summary>
    public class ApplicationDbContext : DbContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ApplicationDbContext"/> class.
        /// </summary>
        /// <param name="options">The options to be used by the DbContext.</param>
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// Gets or sets the Users table.
        /// </summary>
        public DbSet<User> Users { get; set; }

        /// <summary>
        /// Gets or sets the Websites table.
        /// </summary>
        public DbSet<Website> Websites { get; set; }

        /// <summary>
        /// Gets or sets the WebsiteChecks table.
        /// </summary>
        public DbSet<WebsiteCheck> WebsiteChecks { get; set; }

        /// <summary>
        /// Configures the model that was discovered by convention from the entity types.
        /// </summary>
        /// <param name="modelBuilder">The builder being used to construct the model for this context.</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User configuration
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Username)
                    .IsRequired()
                    .HasMaxLength(100);
                entity.Property(e => e.Email)
                    .HasMaxLength(200);
                entity.Property(e => e.PasswordHash)
                    .IsRequired();
                entity.Property(e => e.Role)
                    .IsRequired()
                    .HasMaxLength(50);
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                entity.HasIndex(e => e.Username)
                    .IsUnique();
                entity.HasIndex(e => e.Email)
                    .IsUnique();
                
                // Index for active users query
                entity.HasIndex(e => new { e.IsActive, e.Role });
            });

            // Website configuration
            modelBuilder.Entity<Website>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(200);
                entity.Property(e => e.Url)
                    .IsRequired()
                    .HasMaxLength(500);
                entity.Property(e => e.Method)
                    .IsRequired()
                    .HasMaxLength(10)
                    .HasConversion(
                        v => v.ToUpperInvariant(),
                        v => v)
                    .HasDefaultValue("GET");
                entity.Property(e => e.Headers)
                    .HasColumnType("TEXT");
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                entity.Property(e => e.LastCheckStatus)
                    .HasMaxLength(20);
                
                // Foreign key to User
                entity.HasOne(e => e.User)
                    .WithMany(u => u.Websites)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                
                // Indexes for performance
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.IsActive);
                
                // Unique constraint: a user shouldn't monitor the same URL twice
                entity.HasIndex(e => new { e.UserId, e.Url })
                    .IsUnique();
            });

            // WebsiteCheck configuration
            modelBuilder.Entity<WebsiteCheck>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.StatusCode)
                    .HasMaxLength(10);
                entity.Property(e => e.Status)
                    .IsRequired()
                    .HasMaxLength(20);
                entity.Property(e => e.ErrorMessage)
                    .HasMaxLength(1000);
                entity.Property(e => e.CheckedAt)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
                
                // Foreign key to Website
                entity.HasOne(e => e.Website)
                    .WithMany(w => w.Checks)
                    .HasForeignKey(e => e.WebsiteId)
                    .OnDelete(DeleteBehavior.Cascade);
                
                // Indexes for performance
                entity.HasIndex(e => e.WebsiteId);
                entity.HasIndex(e => e.CheckedAt);
                entity.HasIndex(e => e.Status);
            });
        }
    }
}