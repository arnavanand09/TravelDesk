using Xunit;
using Moq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using backend.Controllers;
using backend.Services;
using backend.Models.DTOs;
using System.Threading.Tasks;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _mockAuthService;
    private readonly Mock<ILogger<AuthController>> _mockLogger;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        // Arrange (global setup for all tests in this class)
        _mockAuthService = new Mock<IAuthService>();
        _mockLogger = new Mock<ILogger<AuthController>>();
        _controller = new AuthController(_mockAuthService.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOkResult_WithSuccessResponse()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "test@example.com", Password = "Password123" };
        var successResponse = new LoginResponseDto
        {
            Success = true,
            Token = "fake-jwt-token",
            User = new UserDto()
        };
        _mockAuthService.Setup(s => s.LoginAsync(loginDto))
            .ReturnsAsync(successResponse);

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<LoginResponseDto>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal("fake-jwt-token", response.Token);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorizedResult()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "test@example.com", Password = "WrongPassword" };
        var failureResponse = new LoginResponseDto
        {
            Success = false,
            Message = "Invalid email or password"
        };
        _mockAuthService.Setup(s => s.LoginAsync(loginDto))
            .ReturnsAsync(failureResponse);

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<LoginResponseDto>(unauthorizedResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Invalid email or password", response.Message);
    }

    [Fact]
    public async Task Login_WithInvalidModel_ReturnsBadRequestResult()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "invalid-email" };
        _controller.ModelState.AddModelError("Email", "Invalid email format");

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<LoginResponseDto>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Invalid input data", response.Message);
    }

    [Fact]
    public void Logout_ReturnsOkResult()
    {
        // Arrange is done in the constructor

        // Act
        var result = _controller.Logout();

        // Assert
        Assert.IsType<OkObjectResult>(result);
    }
}