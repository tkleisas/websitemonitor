using System.Text.RegularExpressions;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Service for validating password strength and requirements
    /// </summary>
    public class PasswordValidator : IPasswordValidator
    {
        private readonly ILogger<PasswordValidator> _logger;

        public PasswordValidator(ILogger<PasswordValidator> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Validates a password against strength requirements
        /// </summary>
        /// <param name="password">The password to validate</param>
        /// <returns>A validation result with success status and error message if any</returns>
        public PasswordValidationResult Validate(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return PasswordValidationResult.Failure("Password cannot be empty");
            }

            var errors = new List<string>();

            // Minimum length check
            if (password.Length < 8)
            {
                errors.Add("Password must be at least 8 characters long");
            }

            // Maximum length check (reasonable limit)
            if (password.Length > 100)
            {
                errors.Add("Password cannot exceed 100 characters");
            }

            // Check for at least one uppercase letter
            if (!Regex.IsMatch(password, "[A-Z]"))
            {
                errors.Add("Password must contain at least one uppercase letter (A-Z)");
            }

            // Check for at least one lowercase letter
            if (!Regex.IsMatch(password, "[a-z]"))
            {
                errors.Add("Password must contain at least one lowercase letter (a-z)");
            }

            // Check for at least one digit
            if (!Regex.IsMatch(password, "[0-9]"))
            {
                errors.Add("Password must contain at least one digit (0-9)");
            }

            // Check for at least one special character
            if (!Regex.IsMatch(password, "[!@#$%^&*(),.?\":{}|<>]"))
            {
                errors.Add("Password must contain at least one special character (!@#$%^&*(),.?\":{}|<>)");
            }

            // Check for common weak passwords (basic check)
            var weakPasswords = new[] { "password", "12345678", "qwerty", "admin", "letmein" };
            if (weakPasswords.Any(weak => password.Equals(weak, StringComparison.OrdinalIgnoreCase)))
            {
                errors.Add("Password is too common or weak");
            }

            // Check for sequential characters
            //if (HasSequentialCharacters(password, 3))
            //{
            //    errors.Add("Password contains too many sequential characters");
            //}

            // Check for repeated characters
            //if (HasRepeatedCharacters(password, 3))
            //{
            //    errors.Add("Password contains too many repeated characters");
            //}

            if (errors.Any())
            {
                _logger.LogWarning("Password validation failed with {ErrorCount} errors", errors.Count);
                return PasswordValidationResult.Failure(string.Join(" ", errors));
            }

            _logger.LogDebug("Password validation passed");
            return PasswordValidationResult.Success();
        }

        /// <summary>
        /// Checks if a string contains sequential characters
        /// </summary>
        private bool HasSequentialCharacters(string input, int sequenceLength)
        {
            for (int i = 0; i <= input.Length - sequenceLength; i++)
            {
                var sequence = input.Substring(i, sequenceLength);
                if (IsSequential(sequence))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Checks if a string is sequential (e.g., "abc", "123", "xyz")
        /// </summary>
        private bool IsSequential(string input)
        {
            // Check for ascending sequence
            bool ascending = true;
            for (int i = 1; i < input.Length; i++)
            {
                if (input[i] != input[i - 1] + 1)
                {
                    ascending = false;
                    break;
                }
            }

            // Check for descending sequence
            bool descending = true;
            for (int i = 1; i < input.Length; i++)
            {
                if (input[i] != input[i - 1] - 1)
                {
                    descending = false;
                    break;
                }
            }

            return ascending || descending;
        }

        /// <summary>
        /// Checks if a string contains repeated characters
        /// </summary>
        private bool HasRepeatedCharacters(string input, int repeatCount)
        {
            for (int i = 0; i <= input.Length - repeatCount; i++)
            {
                var segment = input.Substring(i, repeatCount);
                if (segment.Distinct().Count() == 1)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Generates a random strong password
        /// </summary>
        public string GenerateStrongPassword(int length = 12)
        {
            if (length < 8)
            {
                length = 8;
            }

            const string uppercase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lowercase = "abcdefghijkmnpqrstuvwxyz";
            const string digits = "23456789";
            const string special = "!@#$%^&*";

            var random = new Random();
            var passwordChars = new List<char>();

            // Ensure at least one of each required character type
            passwordChars.Add(uppercase[random.Next(uppercase.Length)]);
            passwordChars.Add(lowercase[random.Next(lowercase.Length)]);
            passwordChars.Add(digits[random.Next(digits.Length)]);
            passwordChars.Add(special[random.Next(special.Length)]);

            // Fill the rest with random characters from all sets
            var allChars = uppercase + lowercase + digits + special;
            for (int i = passwordChars.Count; i < length; i++)
            {
                passwordChars.Add(allChars[random.Next(allChars.Length)]);
            }

            // Shuffle the characters
            var shuffled = passwordChars.OrderBy(x => random.Next()).ToArray();
            return new string(shuffled);
        }
    }

    /// <summary>
    /// Result of password validation
    /// </summary>
    public class PasswordValidationResult
    {
        public bool IsValid { get; }
        public string? ErrorMessage { get; }

        private PasswordValidationResult(bool isValid, string? errorMessage)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }

        public static PasswordValidationResult Success()
        {
            return new PasswordValidationResult(true, null);
        }

        public static PasswordValidationResult Failure(string errorMessage)
        {
            return new PasswordValidationResult(false, errorMessage);
        }
    }

    /// <summary>
    /// Interface for password validation
    /// </summary>
    public interface IPasswordValidator
    {
        PasswordValidationResult Validate(string password);
        string GenerateStrongPassword(int length = 12);
    }
}