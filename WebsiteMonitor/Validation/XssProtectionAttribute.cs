using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace WebsiteMonitor.Validation
{
    /// <summary>
    /// Validation attribute to protect against XSS attacks in user input
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
    public class XssProtectionAttribute : ValidationAttribute
    {
        private static readonly Regex[] _xssPatterns = new[]
        {
            // Script tags and event handlers
            new Regex(@"<script.*?>.*?</script>", RegexOptions.IgnoreCase | RegexOptions.Singleline),
            new Regex(@"javascript:", RegexOptions.IgnoreCase),
            new Regex(@"on\w+\s*=", RegexOptions.IgnoreCase), // onclick, onload, etc.
            
            // Dangerous HTML tags
            new Regex(@"<iframe.*?>", RegexOptions.IgnoreCase | RegexOptions.Singleline),
            new Regex(@"<frame.*?>", RegexOptions.IgnoreCase | RegexOptions.Singleline),
            new Regex(@"<object.*?>", RegexOptions.IgnoreCase | RegexOptions.Singleline),
            new Regex(@"<embed.*?>", RegexOptions.IgnoreCase | RegexOptions.Singleline),
            new Regex(@"<applet.*?>", RegexOptions.IgnoreCase | RegexOptions.Singleline),
            
            // Dangerous attributes
            new Regex(@"\b(href|src|data|action)\s*=\s*[\""\']?\s*javascript:", RegexOptions.IgnoreCase),
            new Regex(@"\bstyle\s*=\s*[\""\'].*?expression\s*\(.*?\)", RegexOptions.IgnoreCase),
            
            // SQL injection patterns (basic)
            new Regex(@"\b(union\s+select|select\s+.*\s+from|insert\s+into|update\s+.*\s+set|delete\s+from|drop\s+table|create\s+table)\b", RegexOptions.IgnoreCase),
            
            // Command injection patterns
            new Regex(@"[;&|`\$\n\r]", RegexOptions.None)
        };

        /// <summary>
        /// Validates that the value does not contain XSS patterns
        /// </summary>
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
            {
                return ValidationResult.Success;
            }

            var input = value.ToString()!;

            foreach (var pattern in _xssPatterns)
            {
                if (pattern.IsMatch(input))
                {
                    return new ValidationResult($"Input contains potentially dangerous content: {pattern}");
                }
            }

            return ValidationResult.Success;
        }

        /// <summary>
        /// Sanitizes input by removing potentially dangerous content
        /// </summary>
        public static string Sanitize(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            var sanitized = input;
            foreach (var pattern in _xssPatterns)
            {
                sanitized = pattern.Replace(sanitized, string.Empty);
            }

            // Also encode HTML special characters
            sanitized = System.Net.WebUtility.HtmlEncode(sanitized);
            
            return sanitized;
        }

        /// <summary>
        /// Checks if input contains XSS patterns without sanitizing
        /// </summary>
        public static bool ContainsXss(string input)
        {
            if (string.IsNullOrEmpty(input))
                return false;

            return _xssPatterns.Any(pattern => pattern.IsMatch(input));
        }
    }
}