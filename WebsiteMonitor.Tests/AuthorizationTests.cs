using System.Security.Claims;
using FluentAssertions;
using WebsiteMonitor.Extensions;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;
using Xunit;

namespace WebsiteMonitor.Tests
{
    public class AuthorizationTests
    {
        [Fact]
        public void RoleConstants_ShouldHaveCorrectValues()
        {
            // Arrange & Act
            var adminRole = RoleConstants.Admin;
            var userRole = RoleConstants.User;
            var defaultRole = RoleConstants.DefaultRole;
            var allRoles = RoleConstants.AllRoles;

            // Assert
            adminRole.Should().Be("Admin");
            userRole.Should().Be("User");
            defaultRole.Should().Be("User");
            allRoles.Should().Contain(new[] { "Admin", "User" });
            allRoles.Should().HaveCount(2);
        }

        [Fact]
        public void RoleConstants_IsValidRole_ShouldValidateCorrectly()
        {
            // Arrange & Act & Assert
            RoleConstants.IsValidRole("Admin").Should().BeTrue();
            RoleConstants.IsValidRole("User").Should().BeTrue();
            RoleConstants.IsValidRole("admin").Should().BeFalse(); // case-sensitive
            RoleConstants.IsValidRole("").Should().BeFalse();
            RoleConstants.IsValidRole(null!).Should().BeFalse();
            RoleConstants.IsValidRole("SuperAdmin").Should().BeFalse();
        }

        [Fact]
        public void AuthorizationExtensions_ShouldWorkCorrectly()
        {
            // Arrange
            var adminClaims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Name, "admin"),
                new Claim(ClaimTypes.Role, "Admin"),
                new Claim("Email", "admin@example.com")
            };

            var userClaims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "2"),
                new Claim(ClaimTypes.Name, "user"),
                new Claim(ClaimTypes.Role, "User"),
                new Claim("Email", "user@example.com")
            };

            var adminIdentity = new ClaimsIdentity(adminClaims, "TestAuth");
            var userIdentity = new ClaimsIdentity(userClaims, "TestAuth");
            
            var adminPrincipal = new ClaimsPrincipal(adminIdentity);
            var userPrincipal = new ClaimsPrincipal(userIdentity);

            // Act & Assert for admin
            adminPrincipal.GetUserId().Should().Be(1);
            adminPrincipal.GetUsername().Should().Be("admin");
            adminPrincipal.GetEmail().Should().Be("admin@example.com");
            adminPrincipal.GetRole().Should().Be("Admin");
            adminPrincipal.IsAdmin().Should().BeTrue();
            adminPrincipal.IsUser().Should().BeFalse();
            adminPrincipal.IsAuthenticated().Should().BeTrue();
            adminPrincipal.IsInRole("Admin").Should().BeTrue();
            adminPrincipal.IsInRole("User").Should().BeFalse();

            // Act & Assert for user
            userPrincipal.GetUserId().Should().Be(2);
            userPrincipal.GetUsername().Should().Be("user");
            userPrincipal.GetEmail().Should().Be("user@example.com");
            userPrincipal.GetRole().Should().Be("User");
            userPrincipal.IsAdmin().Should().BeFalse();
            userPrincipal.IsUser().Should().BeTrue();
            userPrincipal.IsAuthenticated().Should().BeTrue();
            userPrincipal.IsInRole("Admin").Should().BeFalse();
            userPrincipal.IsInRole("User").Should().BeTrue();
        }

        [Fact]
        public void AuthorizationHelper_CanManageUser_ShouldWorkCorrectly()
        {
            // Arrange
            var adminClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "Admin")
            }));

            var userClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "2"),
                new Claim(ClaimTypes.Role, "User")
            }));

            var adminUser = new User { Id = 1, Username = "admin", Role = "Admin" };
            var regularUser = new User { Id = 2, Username = "user", Role = "User" };
            var anotherUser = new User { Id = 3, Username = "user2", Role = "User" };

            // Act & Assert - Admin managing users
            AuthorizationHelper.CanManageUser(adminClaims, regularUser).Should().BeTrue(); // Admin can manage regular user
            AuthorizationHelper.CanManageUser(adminClaims, anotherUser).Should().BeTrue(); // Admin can manage another user
            AuthorizationHelper.CanManageUser(adminClaims, adminUser).Should().BeFalse(); // Admin cannot manage self

            // Act & Assert - User managing users
            AuthorizationHelper.CanManageUser(userClaims, regularUser).Should().BeTrue(); // User can manage self
            AuthorizationHelper.CanManageUser(userClaims, anotherUser).Should().BeFalse(); // User cannot manage other users
            AuthorizationHelper.CanManageUser(userClaims, adminUser).Should().BeFalse(); // User cannot manage admin
        }

        [Fact]
        public void AuthorizationHelper_CanDeleteUser_ShouldPreventSelfDeletion()
        {
            // Arrange
            var adminClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "Admin")
            }));

            var adminUser = new User { Id = 1, Username = "admin", Role = "Admin" };
            var regularUser = new User { Id = 2, Username = "user", Role = "User" };

            // Act & Assert
            AuthorizationHelper.CanDeleteUser(adminClaims, adminUser).Should().BeFalse(); // Cannot delete self
            AuthorizationHelper.CanDeleteUser(adminClaims, regularUser).Should().BeTrue(); // Can delete other users
        }

        [Fact]
        public void AuthorizationHelper_GetPermissionDescription_ShouldReturnCorrectDescriptions()
        {
            // Arrange
            var adminClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "Admin")
            }, "TestAuth"));

            var userClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "2"),
                new Claim(ClaimTypes.Role, "User")
            }, "TestAuth"));

            var unauthenticatedClaims = new ClaimsPrincipal(new ClaimsIdentity());

            // Act & Assert
            AuthorizationHelper.GetPermissionDescription(adminClaims).Should().Be("Administrator - Full system access");
            AuthorizationHelper.GetPermissionDescription(userClaims).Should().Be("Regular User - Limited access to own resources");
            AuthorizationHelper.GetPermissionDescription(unauthenticatedClaims).Should().Be("Not authenticated");
        }

        [Fact]
        public void AuthorizationHelper_IsValidRoleTransition_ShouldValidateCorrectly()
        {
            // Arrange
            var adminClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "Admin")
            }));

            var userClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "2"),
                new Claim(ClaimTypes.Role, "User")
            }));

            // Act & Assert - Admin can change roles
            AuthorizationHelper.IsValidRoleTransition("User", "Admin", adminClaims).Should().BeTrue();
            AuthorizationHelper.IsValidRoleTransition("Admin", "User", adminClaims).Should().BeTrue();

            // Act & Assert - User cannot change roles
            AuthorizationHelper.IsValidRoleTransition("User", "Admin", userClaims).Should().BeFalse();
            AuthorizationHelper.IsValidRoleTransition("Admin", "User", userClaims).Should().BeFalse();

            // Act & Assert - Invalid role transitions
            AuthorizationHelper.IsValidRoleTransition("User", "InvalidRole", adminClaims).Should().BeFalse();
            AuthorizationHelper.IsValidRoleTransition("InvalidRole", "Admin", adminClaims).Should().BeFalse();
        }

        [Fact]
        public void AuthorizationHelper_HasAnyRole_ShouldWorkCorrectly()
        {
            // Arrange
            var adminClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Role, "Admin")
            }));

            var userClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Role, "User")
            }));

            // Act & Assert
            AuthorizationHelper.HasAnyRole(adminClaims, "Admin", "User").Should().BeTrue();
            AuthorizationHelper.HasAnyRole(adminClaims, "Admin").Should().BeTrue();
            AuthorizationHelper.HasAnyRole(adminClaims, "User").Should().BeFalse();
            
            AuthorizationHelper.HasAnyRole(userClaims, "Admin", "User").Should().BeTrue();
            AuthorizationHelper.HasAnyRole(userClaims, "User").Should().BeTrue();
            AuthorizationHelper.HasAnyRole(userClaims, "Admin").Should().BeFalse();
            
            AuthorizationHelper.HasAnyRole(userClaims).Should().BeFalse(); // No roles specified
        }

        [Fact]
        public void AuthorizationHelper_HasAllRoles_ShouldWorkCorrectly()
        {
            // Arrange
            var adminUserClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Role, "Admin"),
                new Claim(ClaimTypes.Role, "User") // User with both roles (unlikely but testable)
            }));

            var adminOnlyClaims = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Role, "Admin")
            }));

            // Act & Assert
            AuthorizationHelper.HasAllRoles(adminUserClaims, "Admin", "User").Should().BeTrue();
            AuthorizationHelper.HasAllRoles(adminUserClaims, "Admin").Should().BeTrue();
            AuthorizationHelper.HasAllRoles(adminOnlyClaims, "Admin", "User").Should().BeFalse();
            AuthorizationHelper.HasAllRoles(adminOnlyClaims, "Admin").Should().BeTrue();
        }
    }
}