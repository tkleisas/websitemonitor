using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Claims;
using WebsiteMonitor.Models;
using WebsiteMonitor.Services;
using Xunit;

namespace WebsiteMonitor.Tests
{
    public class SimpleUserServiceTest
    {
        [Fact]
        public void UserService_CanBeCreated()
        {
            // Arrange
            var mockAuthService = new Mock<IAuthService>();
            var mockLogger = new Mock<ILogger<UserService>>();
            
            // Act
            var userService = new UserService(mockAuthService.Object, mockLogger.Object);
            
            // Assert
            Assert.NotNull(userService);
        }
        
        [Fact]
        public async Task DeleteUserAsync_PreventsSelfDeletion_SimpleTest()
        {
            // Arrange
            var mockAuthService = new Mock<IAuthService>();
            var mockLogger = new Mock<ILogger<UserService>>();
            var userService = new UserService(mockAuthService.Object, mockLogger.Object);
            
            var currentUser = new User { Id = 1, Username = "admin", Role = "Admin" };
            var claimsPrincipal = CreateClaimsPrincipal("1");
            
            mockAuthService.Setup(x => x.GetCurrentUserAsync(claimsPrincipal))
                .ReturnsAsync(currentUser);
            
            // Act
            var result = await userService.DeleteUserAsync(1, claimsPrincipal);
            
            // Assert
            Assert.False(result.Success);
            Assert.Equal("You cannot delete your own account", result.ErrorMessage);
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