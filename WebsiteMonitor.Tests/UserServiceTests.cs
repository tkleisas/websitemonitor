using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Claims;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;
using Xunit;

namespace WebsiteMonitor.Tests
{
    public class UserServiceTests
    {
        private readonly Mock<IAuthService> _mockAuthService;
        private readonly Mock<ILogger<UserService>> _mockLogger;
        private readonly UserService _userService;

        public UserServiceTests()
        {
            _mockAuthService = new Mock<IAuthService>();
            _mockLogger = new Mock<ILogger<UserService>>();
            _userService = new UserService(_mockAuthService.Object, _mockLogger.Object);
        }

        [Fact]
        public async Task GetAllUsersAsync_ReturnsUsersFromAuthService()
        {
            // Arrange
            var expectedUsers = new List<User>
            {
                new User { Id = 1, Username = "admin", Role = "Admin" },
                new User { Id = 2, Username = "user1", Role = "User" }
            };
            _mockAuthService.Setup(x => x.GetAllUsersAsync()).ReturnsAsync(expectedUsers);

            // Act
            var result = await _userService.GetAllUsersAsync();

            // Assert
            Assert.Equal(expectedUsers, result);
            _mockAuthService.Verify(x => x.GetAllUsersAsync(), Times.Once);
        }

        [Fact]
        public async Task GetUserByIdAsync_ReturnsUserFromAuthService()
        {
            // Arrange
            var expectedUser = new User { Id = 1, Username = "admin", Role = "Admin" };
            _mockAuthService.Setup(x => x.GetUserByIdAsync(1)).ReturnsAsync(expectedUser);

            // Act
            var result = await _userService.GetUserByIdAsync(1);

            // Assert
            Assert.Equal(expectedUser, result);
            _mockAuthService.Verify(x => x.GetUserByIdAsync(1), Times.Once);
        }

        [Fact]
        public async Task CreateUserAsync_DelegatesToAuthService()
        {
            // Arrange
            var user = new User { Username = "newuser", Role = "User" };
            var password = "Password123!";
            _mockAuthService.Setup(x => x.CreateUserAsync(user, password))
                .ReturnsAsync((true, null));

            // Act
            var result = await _userService.CreateUserAsync(user, password);

            // Assert
            Assert.True(result.Success);
            Assert.Null(result.ErrorMessage);
            _mockAuthService.Verify(x => x.CreateUserAsync(user, password), Times.Once);
        }

        [Fact]
        public async Task UpdateUserAsync_DelegatesToAuthService()
        {
            // Arrange
            var user = new User { Id = 1, Username = "updateduser", Role = "User" };
            _mockAuthService.Setup(x => x.UpdateUserAsync(user))
                .ReturnsAsync((true, null));

            // Act
            var result = await _userService.UpdateUserAsync(user);

            // Assert
            Assert.True(result.Success);
            Assert.Null(result.ErrorMessage);
            _mockAuthService.Verify(x => x.UpdateUserAsync(user), Times.Once);
        }

        [Fact]
        public async Task DeleteUserAsync_PreventsSelfDeletion()
        {
            // Arrange
            var currentUser = new User { Id = 1, Username = "admin", Role = "Admin" };
            var claimsPrincipal = CreateClaimsPrincipal("1");
            _mockAuthService.Setup(x => x.GetCurrentUserAsync(claimsPrincipal))
                .ReturnsAsync(currentUser);

            // Act
            var result = await _userService.DeleteUserAsync(1, claimsPrincipal);

            // Assert
            Assert.False(result.Success);
            Assert.Equal("You cannot delete your own account", result.ErrorMessage);
            _mockAuthService.Verify(x => x.DeleteUserAsync(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task DeleteUserAsync_AllowsDeletionOfOtherUsers()
        {
            // Arrange
            var currentUser = new User { Id = 1, Username = "admin", Role = "Admin" };
            var userToDelete = new User { Id = 2, Username = "user1", Role = "User" };
            var claimsPrincipal = CreateClaimsPrincipal("1");
            
            _mockAuthService.Setup(x => x.GetCurrentUserAsync(claimsPrincipal))
                .ReturnsAsync(currentUser);
            _mockAuthService.Setup(x => x.GetUserByIdAsync(2))
                .ReturnsAsync(userToDelete);
            _mockAuthService.Setup(x => x.DeleteUserAsync(2))
                .ReturnsAsync((true, null));

            // Act
            var result = await _userService.DeleteUserAsync(2, claimsPrincipal);

            // Assert
            Assert.True(result.Success);
            Assert.Null(result.ErrorMessage);
            _mockAuthService.Verify(x => x.DeleteUserAsync(2), Times.Once);
        }

        [Fact]
        public async Task ResetUserPasswordAsync_GeneratesNewPassword()
        {
            // Arrange
            var user = new User { Id = 1, Username = "user1", Role = "User" };
            _mockAuthService.Setup(x => x.GetUserByIdAsync(1))
                .ReturnsAsync(user);
            _mockAuthService.Setup(x => x.ResetPasswordAsync(1, It.IsAny<string>()))
                .ReturnsAsync((true, null));

            // Act
            var result = await _userService.ResetUserPasswordAsync(1);

            // Assert
            Assert.True(result.Success);
            Assert.Null(result.ErrorMessage);
            Assert.NotNull(result.NewPassword);
            Assert.NotEmpty(result.NewPassword);
            _mockAuthService.Verify(x => x.ResetPasswordAsync(1, It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task GetUserStatisticsAsync_ReturnsCorrectStatistics()
        {
            // Arrange
            var users = new List<User>
            {
                new User { Id = 1, Username = "admin", Role = "Admin", IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-10) },
                new User { Id = 2, Username = "user1", Role = "User", IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new User { Id = 3, Username = "user2", Role = "User", IsActive = false, CreatedAt = DateTime.UtcNow.AddDays(-40) },
                new User { Id = 4, Username = "user3", Role = "User", IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-1) }
            };
            _mockAuthService.Setup(x => x.GetAllUsersAsync()).ReturnsAsync(users);

            // Act
            var statistics = await _userService.GetUserStatisticsAsync();

            // Assert
            Assert.Equal(4, statistics.TotalUsers);
            Assert.Equal(3, statistics.ActiveUsers);
            Assert.Equal(1, statistics.AdminUsers);
            Assert.Equal(3, statistics.UserUsers);
            Assert.Equal(3, statistics.RecentUsers); // Created within last 30 days
        }

        [Fact]
        public async Task CanDeleteUserAsync_ReturnsFalseForSelf()
        {
            // Arrange
            var currentUser = new User { Id = 1, Username = "admin", Role = "Admin" };
            var claimsPrincipal = CreateClaimsPrincipal("1");
            _mockAuthService.Setup(x => x.GetCurrentUserAsync(claimsPrincipal))
                .ReturnsAsync(currentUser);

            // Act
            var result = await _userService.CanDeleteUserAsync(1, claimsPrincipal);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task CanDeleteUserAsync_ReturnsTrueForOtherUsers()
        {
            // Arrange
            var currentUser = new User { Id = 1, Username = "admin", Role = "Admin" };
            var claimsPrincipal = CreateClaimsPrincipal("1");
            _mockAuthService.Setup(x => x.GetCurrentUserAsync(claimsPrincipal))
                .ReturnsAsync(currentUser);

            // Act
            var result = await _userService.CanDeleteUserAsync(2, claimsPrincipal);

            // Assert
            Assert.True(result);
        }

        private ClaimsPrincipal CreateClaimsPrincipal(string userId)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId)
            };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            return new ClaimsPrincipal(identity);
        }
    }
}