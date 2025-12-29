using System;

namespace WebsiteMonitor.Services
{
    /// <summary>
    /// Service for hashing and verifying passwords using BCrypt
    /// </summary>
    public class PasswordHasher : IPasswordHasher
    {
        /// <summary>
        /// Hashes a password using BCrypt with a work factor of 12
        /// </summary>
        /// <param name="password">The plain text password to hash</param>
        /// <returns>The hashed password</returns>
        public string HashPassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Password cannot be null or empty", nameof(password));

            return BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
        }

        /// <summary>
        /// Verifies a password against a hash
        /// </summary>
        /// <param name="password">The plain text password to verify</param>
        /// <param name="hashedPassword">The hashed password to verify against</param>
        /// <returns>True if the password matches the hash, false otherwise</returns>
        public bool VerifyPassword(string password, string hashedPassword)
        {
            if (string.IsNullOrWhiteSpace(password))
                return false;

            if (string.IsNullOrWhiteSpace(hashedPassword))
                return false;

            try
            {
                return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                // Invalid hash format
                return false;
            }
        }

        /// <summary>
        /// Checks if a password needs rehashing (e.g., if work factor has increased)
        /// </summary>
        /// <param name="hashedPassword">The hashed password to check</param>
        /// <returns>True if the password needs rehashing, false otherwise</returns>
        public bool NeedsRehash(string hashedPassword)
        {
            if (string.IsNullOrWhiteSpace(hashedPassword))
                return true;

            try
            {
                // Check if the hash needs rehashing based on work factor
                return BCrypt.Net.BCrypt.PasswordNeedsRehash(hashedPassword, 12);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                // Invalid hash format, needs rehashing
                return true;
            }
        }
    }

    /// <summary>
    /// Interface for password hashing operations
    /// </summary>
    public interface IPasswordHasher
    {
        /// <summary>
        /// Hashes a password
        /// </summary>
        string HashPassword(string password);

        /// <summary>
        /// Verifies a password against a hash
        /// </summary>
        bool VerifyPassword(string password, string hashedPassword);

        /// <summary>
        /// Checks if a password needs rehashing
        /// </summary>
        bool NeedsRehash(string hashedPassword);
    }
}