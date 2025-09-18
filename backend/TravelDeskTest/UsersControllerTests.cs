using Xunit;
using Moq;
using Microsoft.AspNetCore.Mvc;
using backend.Controllers;
using backend.Services;
using backend.Models.DTOs;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.Threading.Tasks;

public class UsersControllerTests
{
    private readonly Mock<IUserService> _mockUserService;
    private readonly Mock<ILogger<UsersController>> _mockLogger;
    private readonly UsersController _controller;
    private readonly ClaimsPrincipal _adminUser;

    public UsersControllerTests()
    {
        // Arrange (global setup for all tests in this class)
        _mockUserService = new Mock<IUserService>();
        _mockLogger = new Mock<ILogger<UsersController>>();
        _controller = new UsersController(_mockUserService.Object, _mockLogger.Object);

        // Mock the User property for authenticated requests with an Admin role
        _adminUser = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
        {
            new Claim(ClaimTypes.NameIdentifier, "admin-id"),
            new Claim(ClaimTypes.Email, "admin@example.com"),
            new Claim(ClaimTypes.Role, "Admin")
        }, "mock"));

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = _adminUser }
        };
    }

    [Fact]
    public async Task GetAllUsers_ReturnsOkObjectResult_WithListOfUsers()
    {
        // Arrange
        var users = new List<UserDto> { new UserDto(), new UserDto() };
        _mockUserService.Setup(s => s.GetAllUsersAsync())
            .ReturnsAsync(users);

        // Act
        var result = await _controller.GetAllUsers();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedUsers = Assert.IsType<List<UserDto>>(okResult.Value);
        Assert.Equal(users.Count, returnedUsers.Count);
    }

    [Fact]
    public async Task CreateUser_WithValidModel_ReturnsOkResult_WithSuccessResponse()
    {
        // Arrange
        var createUserDto = new CreateUserDto { Email = "newuser@test.com", Password = "Password123!", Role = "Employee", Department = "IT" };
        var successResponse = new CreateUserResponseDto { Success = true, Message = "User created successfully" };

        _mockUserService.Setup(s => s.CreateUserAsync(createUserDto, "admin@example.com"))
            .ReturnsAsync(successResponse);

        // Act
        var result = await _controller.CreateUser(createUserDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<CreateUserResponseDto>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal("User created successfully", response.Message);
    }

    [Fact]
    public async Task CreateUser_WithInvalidModel_ReturnsBadRequestResult()
    {
        // Arrange
        // This test case specifically checks the ModelState validation failure.
        // We ensure the DTO passes the custom validation but fails ModelState.
        var createUserDto = new CreateUserDto { Email = "invalid-email", Role = "Employee", Department = "IT" };
        _controller.ModelState.AddModelError("Email", "Invalid email format");

        // Act
        var result = await _controller.CreateUser(createUserDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<CreateUserResponseDto>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Invalid input data", response.Message);
    }

    [Fact]
    public async Task GetUser_WithValidId_ReturnsOkResult_WithUser()
    {
        // Arrange
        var userId = "user-1";
        var userDto = new UserDto { Id = userId, Email = "testuser@example.com" };
        _mockUserService.Setup(s => s.GetUserByIdAsync(userId))
            .ReturnsAsync(userDto);

        // Act
        var result = await _controller.GetUser(userId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedUser = Assert.IsType<UserDto>(okResult.Value);
        Assert.Equal(userId, returnedUser.Id);
    }

    [Fact]
    public async Task UpdateUser_WithValidModel_ReturnsOkResult()
    {
        // Arrange
        var userId = "user-1";
        var updateUserDto = new UpdateUserDto { FirstName = "Updated" };
        _mockUserService.Setup(s => s.UpdateUserAsync(userId, updateUserDto, "admin@example.com"))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.UpdateUser(userId, updateUserDto);

        // Assert
        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task DeactivateUser_ReturnsOkResult_WhenSuccessful()
    {
        // Arrange
        var userId = "user-1";
        _mockUserService.Setup(s => s.DeactivateUserAsync(userId, "admin@example.com"))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.DeactivateUser(userId);

        // Assert
        Assert.IsType<OkObjectResult>(result);
    }
}