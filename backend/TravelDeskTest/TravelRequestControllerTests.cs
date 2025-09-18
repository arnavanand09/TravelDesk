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

public class TravelRequestControllerTests
{
    private readonly Mock<ITravelRequestService> _mockTravelRequestService;
    private readonly Mock<ILogger<TravelRequestController>> _mockLogger;
    private readonly TravelRequestController _controller;

    public TravelRequestControllerTests()
    {
        // Arrange (global setup for all tests)
        _mockTravelRequestService = new Mock<ITravelRequestService>();
        _mockLogger = new Mock<ILogger<TravelRequestController>>();
        _controller = new TravelRequestController(_mockTravelRequestService.Object, _mockLogger.Object);

        // Mock the User property for authenticated requests
        var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
        {
            new Claim(ClaimTypes.NameIdentifier, "test-user-id"),
            new Claim(ClaimTypes.Email, "test@example.com")
        }, "mock"));

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
    }

    [Fact]
    public async Task GetMyRequests_ReturnsOkObjectResult_WithListOfRequests()
    {
        // Arrange
        var expectedRequests = new List<EmployeeRequestDto>
        {
            new EmployeeRequestDto(),
            new EmployeeRequestDto()
        };
        _mockTravelRequestService.Setup(s => s.GetUserTravelRequestsAsync("test-user-id"))
            .ReturnsAsync(expectedRequests);

        // Act
        var result = await _controller.GetMyRequests();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var requests = Assert.IsType<List<EmployeeRequestDto>>(okResult.Value);
        Assert.Equal(expectedRequests.Count, requests.Count);
    }

    [Fact]
    public async Task CreateRequest_WithValidModel_ReturnsOkObjectResult_WithSuccessResponse()
    {
        // Arrange
        var requestDto = new CreateTravelRequestDto();
        var successResponse = new TravelRequestResponseDto { Success = true, Message = "Request created" };
        _mockTravelRequestService.Setup(s => s.CreateTravelRequestAsync(requestDto, "test-user-id"))
            .ReturnsAsync(successResponse);

        // Act
        var result = await _controller.CreateRequest(requestDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<TravelRequestResponseDto>(okResult.Value);
        Assert.True(response.Success);
    }

    [Fact]
    public async Task CreateRequest_WithInvalidModel_ReturnsBadRequest_WithErrors()
    {
        // Arrange
        var requestDto = new CreateTravelRequestDto();
        _controller.ModelState.AddModelError("StartDate", "Start Date is required.");

        // Act
        var result = await _controller.CreateRequest(requestDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<TravelRequestResponseDto>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Invalid input data", response.Message);
        Assert.Contains("Start Date is required.", response.Errors);
    }

    [Fact]
    public async Task UpdateRequest_WithValidRequest_ReturnsOkResponse()
    {
        // Arrange
        var requestId = 1;
        var requestDto = new CreateTravelRequestDto();
        _mockTravelRequestService.Setup(s => s.UpdateTravelRequestAsync(requestId, requestDto, "test-user-id"))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.UpdateRequest(requestId, requestDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ActionResponse>(okResult.Value);
        Assert.True(response.Success);
    }

    [Fact]
    public async Task GetRequestDetails_WithValidId_ReturnsOkResult_WithRequest()
    {
        // Arrange
        var requestId = 1;
        var expectedRequest = new EmployeeRequestDto();
        _mockTravelRequestService.Setup(s => s.GetTravelRequestByIdAsync(requestId, "test-user-id"))
            .ReturnsAsync(expectedRequest);

        // Act
        var result = await _controller.GetRequestDetails(requestId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var request = Assert.IsType<EmployeeRequestDto>(okResult.Value);
        Assert.Equal(expectedRequest, request);
    }

    [Fact]
    public async Task GetRequestDetails_WithInvalidId_ReturnsNotFoundResult()
    {
        // Arrange
        var requestId = 999;
        _mockTravelRequestService.Setup(s => s.GetTravelRequestByIdAsync(requestId, "test-user-id"))
            .ReturnsAsync((EmployeeRequestDto)null);

        // Act
        var result = await _controller.GetRequestDetails(requestId);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result.Result);
    }
}