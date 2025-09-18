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
using System.IO;
using System.Text;

public class TravelAdminControllerTests
{
    private readonly Mock<ITravelAdminService> _mockTravelAdminService;
    private readonly Mock<ILogger<TravelAdminController>> _mockLogger;
    private readonly TravelAdminController _controller;
    private readonly string _travelAdminId = "test-travel-admin-id";
    private readonly ClaimsPrincipal _travelAdminUser;

    public TravelAdminControllerTests()
    {
        // Arrange (global setup for all tests in this class)
        _mockTravelAdminService = new Mock<ITravelAdminService>();
        _mockLogger = new Mock<ILogger<TravelAdminController>>();
        _controller = new TravelAdminController(_mockTravelAdminService.Object, _mockLogger.Object);

        // Mock the User property for authenticated requests
        _travelAdminUser = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
        {
            new Claim(ClaimTypes.NameIdentifier, _travelAdminId),
            new Claim(ClaimTypes.Role, "TravelAdmin")
        }, "mock"));

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = _travelAdminUser }
        };
    }

    // ... other tests ...

    [Fact]
    public async Task UploadDocument_WithValidFileAndId_ReturnsOkResult()
    {
        // Arrange
        var requestId = 1;
        var dto = new UploadDocumentDto { DocumentType = "Ticket" };
        var fileContent = "This is a test document.";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(fileContent));
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.Length).Returns(stream.Length); // Ensure a non-zero length
        fileMock.Setup(f => f.FileName).Returns("test.pdf");
        fileMock.Setup(f => f.OpenReadStream()).Returns(stream);

        var successResponse = new ActionResponse { Success = true, Message = "Document uploaded successfully" };
        _mockTravelAdminService.Setup(s => s.UploadDocumentAsync(requestId, _travelAdminId, It.IsAny<IFormFile>(), dto))
            .ReturnsAsync(successResponse);

        // Act
        var result = await _controller.UploadDocument(requestId, fileMock.Object, dto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ActionResponse>(okResult.Value);
        Assert.True(response.Success);
    }

    [Fact]
    public async Task UploadDocument_WithNoFile_ReturnsBadRequest()
    {
        // Arrange
        var requestId = 1;
        var dto = new UploadDocumentDto { DocumentType = "Ticket" };
        IFormFile file = null;

        // Act
        var result = await _controller.UploadDocument(requestId, file, dto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ActionResponse>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Equal("No file uploaded", response.Message);
    }

    // ... other tests ...
}