using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using WebsiteMonitor.Validation;

namespace WebsiteMonitor.Models
{
    /// <summary>
    /// Represents a user in the system with authentication and authorization capabilities.
    /// </summary>
    public class User
    {
        /// <summary>
        /// Gets or sets the unique identifier for the user.
        /// </summary>
        public int Id { get; set; }
        
        /// <summary>
        /// Gets or sets the username used for authentication.
        /// </summary>
        [Required]
        [XssProtection]
        [StringLength(100)]
        public string Username { get; set; } = string.Empty;
        
        /// <summary>
        /// Gets or sets the email address for notifications.
        /// </summary>
        [EmailAddress]
        [XssProtection]
        [StringLength(200)]
        public string? Email { get; set; }
        
        /// <summary>
        /// Gets or sets the hashed password (not stored in plain text).
        /// </summary>
        [Required]
        [JsonIgnore]
        public string PasswordHash { get; set; } = string.Empty;
        
        /// <summary>
        /// Gets or sets the role of the user (Admin or User).
        /// </summary>
        [Required]
        [XssProtection]
        [RegularExpression("^(Admin|User)$", ErrorMessage = "Role must be either 'Admin' or 'User'")]
        [StringLength(50, ErrorMessage = "Role must be either 'Admin' or 'User'")]
        public string Role { get; set; } = "User";
        
        /// <summary>
        /// Gets or sets a value indicating whether the user account is active.
        /// </summary>
        public bool IsActive { get; set; } = true;
        
        /// <summary>
        /// Gets or sets the date and time when the user was created.
        /// </summary>
        public DateTime CreatedAt { get; set; }
        
        /// <summary>
        /// Gets or sets the date and time of the user's last login.
        /// </summary>
        public DateTime? LastLoginAt { get; set; }
        
        /// <summary>
        /// Gets or sets the collection of websites monitored by this user.
        /// </summary>
        [JsonIgnore]
        public ICollection<Website> Websites { get; set; } = new List<Website>();
    }
}