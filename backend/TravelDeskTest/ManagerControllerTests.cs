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

public class ManagerControllerTests
{
    private readonly Mock<IManagerService> _mockManagerService;
    private readonly Mock<ILogger<ManagerController>> _mockLogger;
    private readonly ManagerController _controller;
    private readonly string _managerId = "test-manager-id";
    private readonly ClaimsPrincipal _managerUser;

    public ManagerControllerTests()
    {
        // Arrange (global setup for all tests in this class)
        _mockManagerService = new Mock<IManagerService>();
        _mockLogger = new Mock<ILogger<ManagerController>>();
        _controller = new ManagerController(_mockManagerService.Object, _mockLogger.Object);

        // Mock the User property for authenticated requests
        _managerUser = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
        {
            new Claim(ClaimTypes.NameIdentifier, _managerId),
            new Claim(ClaimTypes.Role, "Manager")
        }, "mock"));

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = _managerUser }
        };
    }

    [Fact]
    public async Task GetAssignedRequests_ReturnsOkObjectResult_WithRequests()
    {
        // Arrange
        var requests = new List<ManagerRequestDto> { new ManagerRequestDto(), new ManagerRequestDto() };
        _mockManagerService.Setup(s => s.GetAssignedRequestsAsync(_managerId))
            .ReturnsAsync(requests);

        // Act
        var result = await _controller.GetAssignedRequests();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedRequests = Assert.IsType<List<ManagerRequestDto>>(okResult.Value);
        Assert.Equal(requests.Count, returnedRequests.Count);
    }

    [Fact]
    public async Task GetDashboardStats_ReturnsOkObjectResult_WithStats()
    {
        // Arrange
        var stats = new ManagerDashboardStats { ApprovedRequests = 5, PendingRequests = 2 };
        _mockManagerService.Setup(s => s.GetDashboardStatsAsync(_managerId))
            .ReturnsAsync(stats);

        // Act
        var result = await _controller.GetDashboardStats();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedStats = Assert.IsType<ManagerDashboardStats>(okResult.Value);
        Assert.Equal(stats.ApprovedRequests, returnedStats.ApprovedRequests);
    }

    [Fact]
    public async Task ApproveRequest_WithValidModelAndRequest_ReturnsOkResult()
    {
        // Arrange
        var requestId = 1;
        var actionDto = new ActionDto { Comments = "Approved" };
        var successResponse = new ActionResponse { Success = true, Message = "Approved" };

        _mockManagerService.Setup(s => s.ApproveRequestAsync(requestId, _managerId, actionDto))
            .ReturnsAsync(successResponse);

        // Act
        var result = await _controller.ApproveRequest(requestId, actionDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ActionResponse>(okResult.Value);
        Assert.True(response.Success);
    }

    [Fact]
    public async Task ApproveRequest_WithInvalidRequest_ReturnsBadRequestResult()
    {
        // Arrange
        var requestId = 1;
        var actionDto = new ActionDto { Comments = "Approved" };
        var failureResponse = new ActionResponse { Success = false, Message = "Request not found" };

        _mockManagerService.Setup(s => s.ApproveRequestAsync(requestId, _managerId, actionDto))
            .ReturnsAsync(failureResponse);

        // Act
        var result = await _controller.ApproveRequest(requestId, actionDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ActionResponse>(badRequestResult.Value);
        Assert.False(response.Success);
    }

    [Fact]
    public async Task DisapproveRequest_WithValidRequest_ReturnsOkResult()
    {
        // Arrange
        var requestId = 2;
        var actionDto = new ActionDto { Comments = "Disapproved" };
        var successResponse = new ActionResponse { Success = true, Message = "Disapproved" };

        _mockManagerService.Setup(s => s.DisapproveRequestAsync(requestId, _managerId, actionDto))
            .ReturnsAsync(successResponse);

        // Act
        var result = await _controller.DisapproveRequest(requestId, actionDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ActionResponse>(okResult.Value);
        Assert.True(response.Success);
    }

    [Fact]
    public async Task GetRequestDetails_WithValidId_ReturnsOkResult()
    {
        // Arrange
        var requestId = 3;
        var requestDto = new ManagerRequestDto { Id = requestId };
        _mockManagerService.Setup(s => s.GetRequestDetailsAsync(requestId, _managerId))
            .ReturnsAsync(requestDto);

        // Act
        var result = await _controller.GetRequestDetails(requestId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedRequest = Assert.IsType<ManagerRequestDto>(okResult.Value);
        Assert.Equal(requestId, returnedRequest.Id);
    }

    [Fact]
    public async Task GetRequestDetails_WithInvalidId_ReturnsNotFoundResult()
    {
        // Arrange
        var requestId = 999;
        _mockManagerService.Setup(s => s.GetRequestDetailsAsync(requestId, _managerId))
            .ReturnsAsync((ManagerRequestDto)null);

        // Act
        var result = await _controller.GetRequestDetails(requestId);

        // Assert
        Assert.IsType<NotFoundResult>(result.Result);
    }
}