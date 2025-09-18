using Xunit;
using Moq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using backend.Data;
using backend.Models;
using backend.Models.DTOs;
using backend.Services;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO;
using System.Text;
using System.Linq;

public class TravelAdminServiceTests
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<ILogger<TravelAdminService>> _mockLogger;
    private readonly Mock<IWebHostEnvironment> _mockEnvironment;
    private readonly Mock<IEmailService> _mockEmailService;
    private readonly TravelAdminService _service;

    public TravelAdminServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "Test_TravelAdmin")
            .Options;
        _context = new ApplicationDbContext(options);

        _mockLogger = new Mock<ILogger<TravelAdminService>>();
        _mockEnvironment = new Mock<IWebHostEnvironment>();
        _mockEmailService = new Mock<IEmailService>();

        _service = new TravelAdminService(
            _context,
            _mockLogger.Object,
            _mockEnvironment.Object,
            _mockEmailService.Object
        );

        _context.Database.EnsureDeleted();
    }

    [Fact]
    public async Task TakeRequestAsync_WithValidRequest_ReturnsSuccess()
    {
        // Arrange
        var travelAdminId = "ta-id-1";
        var requestId = 1;
        var request = new TravelRequest { Id = requestId, Status = RequestStatus.Approved, TravelAdminId = null };
        _context.TravelRequests.Add(request);
        await _context.SaveChangesAsync();
        var dto = new ActionDto();

        // Act
        var result = await _service.TakeRequestAsync(requestId, travelAdminId, dto);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("Request assigned successfully. You can now start booking arrangements.", result.Message);
        var takenRequest = await _context.TravelRequests.FindAsync(requestId);
        Assert.Equal(RequestStatus.AssignedToTravelAdmin, takenRequest.Status);
        Assert.Equal(travelAdminId, takenRequest.TravelAdminId);
    }

    [Fact]
    public async Task UploadDocumentAsync_WithValidFile_ReturnsSuccess()
    {
        // Arrange
        var travelAdminId = "ta-id-1";
        var requestId = 1;
        var employee = new User { Id = "emp-id", FirstName = "Jane", LastName = "Doe" };
        var request = new TravelRequest { Id = requestId, UserId = employee.Id, TravelAdminId = travelAdminId, User = employee, Status = RequestStatus.AssignedToTravelAdmin };
        _context.Users.Add(employee);
        _context.TravelRequests.Add(request);
        await _context.SaveChangesAsync();

        var fileContent = "This is a test document.";
        var fileName = "ticket.pdf";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(fileContent));
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.Length).Returns(stream.Length);
        fileMock.Setup(f => f.FileName).Returns(fileName);
        fileMock.Setup(f => f.OpenReadStream()).Returns(stream);
        fileMock.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<System.Threading.CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockEnvironment.Setup(e => e.ContentRootPath).Returns(Path.GetTempPath());

        var dto = new UploadDocumentDto { DocumentType = "Ticket", Comments = "E-ticket attached." };

        // Act
        var result = await _service.UploadDocumentAsync(requestId, travelAdminId, fileMock.Object, dto);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("Document uploaded successfully", result.Message);

        var updatedRequest = await _context.TravelRequests.FindAsync(requestId);
        Assert.Equal(RequestStatus.BookingInProgress, updatedRequest.Status);

        var bookingDocument = await _context.BookingDocuments.FirstOrDefaultAsync();
        Assert.NotNull(bookingDocument);
        Assert.Equal("Ticket", bookingDocument.DocumentType);
    }

    [Fact]
    public async Task CompleteRequestAsync_WithValidRequest_ReturnsSuccessAndSendsEmail()
    {
        // Arrange
        var travelAdminId = "ta-id-1";
        var requestId = 1;
        var employee = new User { Id = "emp-id", FirstName = "Jane", LastName = "Doe", Email = "jane@example.com" };
        var request = new TravelRequest { Id = requestId, UserId = employee.Id, TravelAdminId = travelAdminId, User = employee, Status = RequestStatus.BookingInProgress };
        var bookingDocument = new BookingDocument { Id = 1, TravelRequestId = requestId, FilePath = "/temp/doc.pdf", DocumentType = "Ticket" };
        _context.Users.Add(employee);
        _context.TravelRequests.Add(request);
        _context.BookingDocuments.Add(bookingDocument);
        await _context.SaveChangesAsync();

        var dto = new ActionDto { Comments = "All bookings are complete." };

        // Act
        var result = await _service.CompleteRequestAsync(requestId, travelAdminId, dto);

        // Assert
        Assert.True(result.Success);

        var completedRequest = await _context.TravelRequests.FindAsync(requestId);
        Assert.Equal(RequestStatus.Completed, completedRequest.Status);

        _mockEmailService.Verify(s => s.SendEmailAsync(
            It.Is<string>(email => email == employee.Email),
            It.IsAny<string>(),
            It.IsAny<string>(),
            null,
            It.IsAny<List<string>>()
        ), Times.Once);
    }
}