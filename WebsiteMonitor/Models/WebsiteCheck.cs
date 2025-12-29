using System.ComponentModel.DataAnnotations;

namespace WebsiteMonitor.Models
{
    /// <summary>
    /// Represents a single monitoring check result for a website.
    /// </summary>
    public class WebsiteCheck
    {
        /// <summary>
        /// Gets or sets the unique identifier for the check.
        /// </summary>
        public int Id { get; set; }
        
        /// <summary>
        /// Gets or sets the ID of the website that was checked.
        /// </summary>
        public int WebsiteId { get; set; }
        
        /// <summary>
        /// Gets or sets a value indicating whether the check was successful.
        /// </summary>
        public bool Success { get; set; }
        
        /// <summary>
        /// Gets or sets the HTTP status code returned by the website.
        /// </summary>
        public string? StatusCode { get; set; }
        
        /// <summary>
        /// Gets or sets the response time in milliseconds.
        /// </summary>
        public long? ResponseTimeMs { get; set; }
        
        /// <summary>
        /// Gets or sets the status of the check ("Up", "Down", or "Unknown").
        /// </summary>
        [RegularExpression("^(Up|Down|Unknown)$", ErrorMessage = "Status must be 'Up', 'Down', or 'Unknown'")]
        public string Status { get; set; } = "Unknown"; // "Up", "Down", "Unknown"
        
        /// <summary>
        /// Gets or sets any error message if the check failed.
        /// </summary>
        public string? ErrorMessage { get; set; }
        
        /// <summary>
        /// Gets or sets the date and time when the check was performed.
        /// </summary>
        public DateTime CheckedAt { get; set; }
        
        /// <summary>
        /// Gets or sets the website that was checked.
        /// </summary>
        public Website? Website { get; set; }
    }
}