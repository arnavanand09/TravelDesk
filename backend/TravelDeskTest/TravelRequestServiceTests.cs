using Xunit;
using Moq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using backend.Data;
using backend.Models;
using backend.Models.DTOs;
using backend.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

public class TravelRequestServiceTests
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<TravelRequestService>> _mockLogger;
    private readonly Mock<IEmailService> _mockEmailService;
    private readonly TravelRequestService _service;

    public TravelRequestServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "Test_TravelRequests")
            .Options;
        _context = new ApplicationDbContext(options);

        _mockLogger = new Mock<ILogger<TravelRequestService>>();
        _mockEmailService = new Mock<IEmailService>();
        _service = new TravelRequestService(_context, _mockLogger.Object, _mockEmailService.Object);

        // Ensure the database is clean before each test
        _context.Database.EnsureDeleted();
    }

    [Fact]
    public async Task CreateTravelRequestAsync_WithValidData_ReturnsSuccess()
    {
        // Arrange
        var user = new User { Id = "test-user-id", Email = "employee@example.com", FirstName = "John", LastName = "Doe", Department = "IT", ManagerName = "Jane Smith" };
        var manager = new User { Id = "mgr-id", Email = "manager@example.com", FirstName = "Jane", LastName = "Smith" };
        _context.Users.Add(user);
        _context.Users.Add(manager);
        await _context.SaveChangesAsync();

        var requestDto = new CreateTravelRequestDto
        {
            ProjectName = "Project Alpha",
            Reason = "Client Meeting",
            BookingType = "Air",
            FlightType = "Domestic"
        };

        // Act
        var result = await _service.CreateTravelRequestAsync(requestDto, user.Id);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("Travel request submitted successfully and sent to your manager for approval", result.Message);
        Assert.NotNull(result.TravelRequest);
        _mockEmailService.Verify(s => s.SendEmailAsync(
            It.Is<string>(email => email == manager.Email),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.Is<string>(from => from == user.Email),
            null
        ), Times.Once);
    }

    [Fact]
    public async Task GetUserTravelRequestsAsync_ReturnsCorrectRequests()
    {
        // Arrange
        var userId = "test-user-id";
        var user = new User { Id = userId, Email = "test@example.com", FirstName = "John", LastName = "Doe" };
        var request1 = new TravelRequest { Id = 1, UserId = userId, ProjectName = "Project A", User = user };
        var request2 = new TravelRequest { Id = 2, UserId = userId, ProjectName = "Project B", User = user };
        _context.Users.Add(user);
        _context.TravelRequests.Add(request1);
        _context.TravelRequests.Add(request2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetUserTravelRequestsAsync(userId);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(result, r => r.ProjectName == "Project A");
        Assert.Contains(result, r => r.ProjectName == "Project B");
    }

    [Fact]
    public async Task UpdateTravelRequestAsync_WhenRequestIsReturnedToEmployee_ReturnsTrue()
    {
        // Arrange
        var userId = "test-user-id";
        var request = new TravelRequest { Id = 1, UserId = userId, Status = RequestStatus.ReturnedToEmployee };
        _context.TravelRequests.Add(request);
        await _context.SaveChangesAsync();

        var updateDto = new CreateTravelRequestDto { ProjectName = "Updated Project", BookingType = "Air", Reason = "Updated Reason" };

        // Act
        var result = await _service.UpdateTravelRequestAsync(request.Id, updateDto, userId);

        // Assert
        Assert.True(result);
        var updatedRequest = await _context.TravelRequests.FindAsync(1);
        Assert.Equal("Updated Project", updatedRequest.ProjectName);
        Assert.Equal(RequestStatus.InReview, updatedRequest.Status);
    }
}