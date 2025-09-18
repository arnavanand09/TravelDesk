using Xunit;
using Moq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Identity;
using backend.Data;
using backend.Models;
using backend.Models.DTOs;
using backend.Services;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

public class AuthServiceTests
{
    private readonly Mock<UserManager<User>> _mockUserManager;
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<AuthService>> _mockLogger;
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        var userStore = new Mock<IUserStore<User>>();
        _mockUserManager = new Mock<UserManager<User>>(
            userStore.Object, null, null, null, null, null, null, null, null);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "Test_AuthService")
            .Options;
        _context = new ApplicationDbContext(options);

        _mockLogger = new Mock<ILogger<AuthService>>();

        // ✅ Use real in-memory configuration instead of mock
        var configBuilder = new ConfigurationBuilder();
        configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
        {
            {"Jwt:Key", "thisisalongkeyforencryptionanddecryption"},
            {"Jwt:Issuer", "TestIssuer"},
            {"Jwt:Audience", "TestAudience"}
        });
        var configuration = configBuilder.Build();

        _service = new AuthService(_mockUserManager.Object, _context, configuration, _mockLogger.Object);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsSuccessResponse()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "testuser@example.com", Password = "Password123!" };
        var user = new User { Id = "test-user-id", Email = "testuser@example.com", FirstName = "Test", LastName = "User", IsActive = true };
        var roles = new List<string> { "Employee" };

        _mockUserManager.Setup(u => u.FindByEmailAsync(loginDto.Email)).ReturnsAsync(user);
        _mockUserManager.Setup(u => u.CheckPasswordAsync(user, loginDto.Password)).ReturnsAsync(true);
        _mockUserManager.Setup(u => u.GetRolesAsync(user)).ReturnsAsync(roles);

        // Act
        var result = await _service.LoginAsync(loginDto);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Token);
        Assert.Equal("Employee", result.User.Role);
    }

    [Fact]
    public async Task LoginAsync_WithInvalidPassword_ReturnsFailureResponse()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "testuser@example.com", Password = "WrongPassword" };
        var user = new User { Id = "test-user-id", Email = "testuser@example.com", FirstName = "Test", LastName = "User", IsActive = true };

        _mockUserManager.Setup(u => u.FindByEmailAsync(loginDto.Email)).ReturnsAsync(user);
        _mockUserManager.Setup(u => u.CheckPasswordAsync(user, loginDto.Password)).ReturnsAsync(false);

        // Act
        var result = await _service.LoginAsync(loginDto);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("Invalid email or password", result.Message);
    }

    [Fact]
    public async Task LoginAsync_WithInactiveUser_ReturnsFailureResponse()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "inactive@example.com", Password = "Password123!" };
        var user = new User { Id = "inactive-id", Email = "inactive@example.com", IsActive = false };

        _mockUserManager.Setup(u => u.FindByEmailAsync(loginDto.Email)).ReturnsAsync(user);

        // Act
        var result = await _service.LoginAsync(loginDto);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("Invalid email or password", result.Message);
    }
}
