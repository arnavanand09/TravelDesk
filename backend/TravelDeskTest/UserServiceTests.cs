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
using System.Linq;

public class UserServiceTests
{
    private readonly Mock<UserManager<User>> _mockUserManager;
    private readonly Mock<RoleManager<IdentityRole>> _mockRoleManager;
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<UserService>> _mockLogger;
    private readonly Mock<IEmailService> _mockEmailService;
    private readonly UserService _service;

    public UserServiceTests()
    {
        var userStore = new Mock<IUserStore<User>>();
        _mockUserManager = new Mock<UserManager<User>>(
            userStore.Object, null, null, null, null, null, null, null, null);

        var roleStore = new Mock<IRoleStore<IdentityRole>>();
        _mockRoleManager = new Mock<RoleManager<IdentityRole>>(
            roleStore.Object, null, null, null, null);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "Test_Users")
            .Options;
        _context = new ApplicationDbContext(options);

        _mockLogger = new Mock<ILogger<UserService>>();
        _mockEmailService = new Mock<IEmailService>();

        _service = new UserService(
            _mockUserManager.Object,
            _mockRoleManager.Object,
            _context,
            _mockLogger.Object,
            _mockEmailService.Object
        );

        _context.Database.EnsureDeleted();
    }

    [Fact]
    public async Task CreateUserAsync_WithValidData_ReturnsSuccess()
    {
        // Arrange
        var createUserDto = new CreateUserDto
        {
            Email = "newuser@example.com",
            Password = "Password123!",
            FirstName = "New",
            LastName = "User",
            Department = "Sales",
            Role = "Employee",
            IsActive = true
        };

        _mockRoleManager.Setup(r => r.RoleExistsAsync("Employee")).ReturnsAsync(true);
        _mockUserManager.Setup(u => u.FindByEmailAsync("newuser@example.com")).ReturnsAsync((User)null);
        _mockUserManager.Setup(u => u.CreateAsync(It.IsAny<User>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        _mockUserManager.Setup(u => u.AddToRoleAsync(It.IsAny<User>(), "Employee"))
            .ReturnsAsync(IdentityResult.Success);

        // Mock the User ID generation
        _mockUserManager.Setup(u => u.CreateAsync(It.IsAny<User>(), It.IsAny<string>()))
            .Callback<User, string>((user, password) => user.Id = "EMP001")
            .ReturnsAsync(IdentityResult.Success);

        // Act
        var result = await _service.CreateUserAsync(createUserDto, "admin@example.com");

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.User);
        Assert.Equal("User created successfully", result.Message);
        _mockEmailService.Verify(e => e.SendEmailAsync(
            "newuser@example.com",
            "Welcome to TravelDesk!",
            It.IsAny<string>(),
            null,
            null
        ), Times.Once);
    }

    [Fact]
    public async Task DeactivateUserAsync_WhenUserExists_ReturnsTrue()
    {
        // Arrange
        var userId = "user123";
        var user = new User { Id = userId, IsActive = true };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.DeactivateUserAsync(userId, "admin@example.com");

        // Assert
        Assert.True(result);
        var deactivatedUser = await _context.Users.FindAsync(userId);
        Assert.False(deactivatedUser.IsActive);
    }

    [Fact]
    public async Task GetUserByIdAsync_WhenUserExists_ReturnsUserDto()
    {
        // Arrange
        var userId = "user123";
        var user = new User { Id = userId, Email = "test@user.com", IsActive = true, FirstName = "Test" };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        _mockUserManager.Setup(u => u.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Employee" });

        // Act
        var result = await _service.GetUserByIdAsync(userId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(userId, result.Id);
        Assert.Equal("test@user.com", result.Email);
    }
}