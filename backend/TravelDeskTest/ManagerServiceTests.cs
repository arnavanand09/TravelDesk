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

public class ManagerServiceTests
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<ManagerService>> _mockLogger;
    private readonly Mock<IEmailService> _mockEmailService;
    private readonly Mock<UserManager<User>> _mockUserManager;
    private readonly ManagerService _service;

    public ManagerServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "Test_Manager_Service")
            .Options;
        _context = new ApplicationDbContext(options);

        _mockLogger = new Mock<ILogger<ManagerService>>();
        _mockEmailService = new Mock<IEmailService>();

        var userStore = new Mock<IUserStore<User>>();
        _mockUserManager = new Mock<UserManager<User>>(
            userStore.Object, null, null, null, null, null, null, null, null);

        _service = new ManagerService(
            _context,
            _mockLogger.Object,
            _mockEmailService.Object,
            _mockUserManager.Object
        );

        _context.Database.EnsureDeleted();
    }

    [Fact]
    public async Task ApproveRequestAsync_WithValidRequest_ReturnsSuccessAndNotifiesAdmins()
    {
        // Arrange
        var employee = new User { Id = "emp1", FirstName = "Emily", LastName = "Employee", ManagerName = "Mary Manager", Email = "emily@example.com" };
        var manager = new User { Id = "mgr1", FirstName = "Mary", LastName = "Manager", Email = "mary@example.com" };
        var travelAdmins = new List<User> { new User { Id = "ta1", Email = "ta1@example.com" }, new User { Id = "ta2", Email = "ta2@example.com" } };

        _context.Users.Add(employee);
        _context.Users.Add(manager);
        _context.TravelRequests.Add(new TravelRequest
        {
            Id = 1,
            UserId = "emp1",
            ProjectName = "Project Phoenix",
            Status = RequestStatus.InReview,
            User = employee
        });
        await _context.SaveChangesAsync();

        _mockUserManager.Setup(um => um.GetUsersInRoleAsync("Travel Admin")).ReturnsAsync(travelAdmins);
        var dto = new ActionDto { Comments = "Looks good, approved." };

        // Act
        var result = await _service.ApproveRequestAsync(1, "mgr1", dto);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("Travel request approved successfully. It is now available for Travel Admin assignment.", result.Message);

        var approvedRequest = await _context.TravelRequests.FindAsync(1);
        Assert.Equal(RequestStatus.Approved, approvedRequest.Status);

        _mockEmailService.Verify(s => s.SendEmailAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.Is<string>(from => from == manager.Email),
            null
        ), Times.Exactly(travelAdmins.Count));
    }

    [Fact]
    public async Task DisapproveRequestAsync_WithValidRequest_ReturnsSuccessAndNotifiesEmployee()
    {
        // Arrange
        var employee = new User { Id = "emp1", FirstName = "Emily", LastName = "Employee", ManagerName = "Mary Manager", Email = "emily@example.com" };
        var manager = new User { Id = "mgr1", FirstName = "Mary", LastName = "Manager", Email = "mary@example.com" };

        _context.Users.Add(employee);
        _context.Users.Add(manager);
        _context.TravelRequests.Add(new TravelRequest
        {
            Id = 1,
            UserId = "emp1",
            ProjectName = "Project Phoenix",
            Status = RequestStatus.InReview,
            User = employee
        });
        await _context.SaveChangesAsync();

        var dto = new ActionDto { Comments = "Not approved due to budget." };

        // Act
        var result = await _service.DisapproveRequestAsync(1, "mgr1", dto);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("Travel request has been rejected. Employee has been notified.", result.Message);

        var disapprovedRequest = await _context.TravelRequests.FindAsync(1);
        Assert.Equal(RequestStatus.Rejected, disapprovedRequest.Status);

        _mockEmailService.Verify(s => s.SendEmailAsync(
            It.Is<string>(email => email == employee.Email),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.Is<string>(from => from == manager.Email),
            null
        ), Times.Once);
    }

    [Fact]
    public async Task GetDashboardStatsAsync_ReturnsCorrectStats()
    {
        // Arrange
        var managerId = "mgr1";
        var manager = new User { Id = managerId, FirstName = "Mary", LastName = "Manager", Email = "mary@example.com" };
        _context.Users.Add(manager);

        // Create requests for the manager
        var requests = new List<TravelRequest>
        {
            new TravelRequest { Id = 1, User = new User { FirstName = "Emp", LastName = "One", ManagerName = "Mary Manager" }, Status = RequestStatus.InReview },
            new TravelRequest { Id = 2, User = new User { FirstName = "Emp", LastName = "Two", ManagerName = "Mary Manager" }, Status = RequestStatus.InReview },
            new TravelRequest { Id = 3, User = new User { FirstName = "Emp", LastName = "Three", ManagerName = "Mary Manager" }, Status = RequestStatus.Approved },
            new TravelRequest { Id = 4, User = new User { FirstName = "Emp", LastName = "Four", ManagerName = "Mary Manager" }, Status = RequestStatus.ReturnedToEmployee }
        };
        _context.TravelRequests.AddRange(requests);
        await _context.SaveChangesAsync();

        // Act
        var stats = await _service.GetDashboardStatsAsync(managerId);

        // Assert
        Assert.Equal(2, stats.PendingRequests);
        Assert.Equal(1, stats.ApprovedRequests);
        Assert.Equal(1, stats.ReturnedRequests);
        Assert.Equal(4, stats.TotalRequests);
    }
}