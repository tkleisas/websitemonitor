using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using WebsiteMonitor.Validation;
using System.Text.RegularExpressions;

namespace WebsiteMonitor.Models
{
    /// <summary>
    /// Represents a website being monitored by the system.
    /// </summary>
    public class Website : IValidatableObject
    {
        /// <summary>
        /// Gets or sets the unique identifier for the website.
        /// </summary>
        public int Id { get; set; }
        
        /// <summary>
        /// Gets or sets the display name of the website.
        /// </summary>
        [Required]
        [XssProtection]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;
        
        /// <summary>
        /// Gets or sets the URL to monitor.
        /// </summary>
        [Required]
        [XssProtection]
        [StringLength(500)]
        [Url]
        public string Url { get; set; } = string.Empty;
        
        /// <summary>
        /// Gets or sets the HTTP method to use for checking (GET or HEAD).
        /// </summary>
        [Required]
        [XssProtection]
        [RegularExpression("^(GET|HEAD)$", ErrorMessage = "Method must be either 'GET' or 'HEAD'")]
        public string Method { get; set; } = "GET"; // GET or HEAD
        
        /// <summary>
        /// Gets or sets the custom HTTP headers as a JSON string.
        /// </summary>
        [XssProtection]
        public string? Headers { get; set; } // JSON string of headers
        
        /// <summary>
        /// Gets or sets the interval between checks in minutes.
        /// </summary>
        [Required]
        [Range(1, 1440)]
        public int CheckIntervalMinutes { get; set; } = 5;
        
        /// <summary>
        /// Gets or sets the date and time when the website was last checked.
        /// </summary>
        public DateTime? LastCheckedAt { get; set; }
        
        /// <summary>
        /// Gets or sets the status from the last check ("Up", "Down", or "Unknown").
        /// </summary>
        [XssProtection]
        [RegularExpression("^(Up|Down|Unknown)$", ErrorMessage = "Status must be 'Up', 'Down', or 'Unknown'")]
        public string? LastCheckStatus { get; set; } // "Up", "Down", "Unknown"
        
        /// <summary>
        /// Gets or sets the response time in milliseconds from the last check.
        /// </summary>
        public long? LastResponseTimeMs { get; set; }
        
        /// <summary>
        /// Gets or sets a value indicating whether monitoring is active for this website.
        /// </summary>
        public bool IsActive { get; set; } = true;
        
        /// <summary>
        /// Gets or sets the date and time when the website was added to monitoring.
        /// </summary>
        public DateTime CreatedAt { get; set; }
        
        /// <summary>
        /// Gets or sets the ID of the user who owns this website.
        /// </summary>
        public int UserId { get; set; }
        
        /// <summary>
        /// Gets or sets the user who owns this website.
        /// </summary>
        public User? User { get; set; }
        
        /// <summary>
        /// Gets or sets the collection of check results for this website.
        /// </summary>
        public ICollection<WebsiteCheck> Checks { get; set; } = new List<WebsiteCheck>();
        
        /// <summary>
        /// Validates the Website model, including JSON validation for Headers.
        /// </summary>
        /// <param name="validationContext">Validation context.</param>
        /// <returns>Validation results.</returns>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var results = new List<ValidationResult>();
            
            // Validate JSON headers if present
            if (!string.IsNullOrEmpty(Headers))
            {
                try
                {
                    JsonDocument.Parse(Headers);
                }
                catch (JsonException ex)
                {
                    results.Add(new ValidationResult($"Invalid JSON in headers: {ex.Message}", new[] { nameof(Headers) }));
                }
            }
            
            // Validate URL format more strictly
            if (!string.IsNullOrEmpty(Url))
            {
                if (!Uri.TryCreate(Url, UriKind.Absolute, out var uriResult) || 
                    !(uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps))
                {
                    results.Add(new ValidationResult("URL must be a valid HTTP or HTTPS URL", new[] { nameof(Url) }));
                }
            }
            
            return results;
        }
        
        /// <summary>
        /// Deserializes the Headers JSON string into a dictionary.
        /// </summary>
        /// <returns>A dictionary of headers, or null if Headers is empty or invalid.</returns>
        public Dictionary<string, string>? GetHeaders()
        {
            if (string.IsNullOrEmpty(Headers))
                return null;
            
            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, string>>(Headers);
            }
            catch
            {
                return null;
            }
        }
        
        /// <summary>
        /// Serializes a dictionary of headers into JSON and stores it in the Headers property.
        /// </summary>
        /// <param name="headers">The headers dictionary to serialize.</param>
        public void SetHeaders(Dictionary<string, string>? headers)
        {
            Headers = headers == null ? null : JsonSerializer.Serialize(headers);
        }
    }
}