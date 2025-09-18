using backend.Data;
using backend.Models;
using backend.Models.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace backend.Services
{
    public class TravelRequestService : ITravelRequestService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<TravelRequestService> _logger;
        private readonly IEmailService _emailService;

        public TravelRequestService(ApplicationDbContext context, ILogger<TravelRequestService> logger, IEmailService emailService)
        {
            _context = context;
            _logger = logger;
            _emailService = emailService;
        }

        public async Task<List<EmployeeRequestDto>> GetUserTravelRequestsAsync(string userId)
        {
            try
            {
                var requests = await _context.TravelRequests
                    .Where(tr => tr.UserId == userId)
                    .Include(tr => tr.Documents)
                    .Include(tr => tr.BookingDocuments)
                    .OrderByDescending(tr => tr.CreatedAt)
                    .ToListAsync();

                return requests.Select(MapToEmployeeDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving travel requests for user {userId}");
                throw;
            }
        }

        public async Task<TravelRequestResponseDto> CreateTravelRequestAsync(CreateTravelRequestDto request, string userId)
        {
            try
            {
                _logger.LogInformation($"Creating new travel request for user: {userId}");

                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return new TravelRequestResponseDto { Success = false, Message = "User not found" };
                }

                var manager = await _context.Users.FirstOrDefaultAsync(u => u.FirstName + " " + u.LastName == user.ManagerName);

                // Parse and validate BookingType enum
                if (!Enum.TryParse<BookingType>(request.BookingType, true, out var bookingType))
                {
                    return new TravelRequestResponseDto
                    {
                        Success = false,
                        Message = "Invalid booking type specified",
                        Errors = new List<string> { $"Invalid booking type: '{request.BookingType}'" }
                    };
                }

                // Parse FlightType if provided
                FlightType? flightType = null;
                if (!string.IsNullOrEmpty(request.FlightType))
                {
                    if (!Enum.TryParse<FlightType>(request.FlightType, true, out var parsedFlightType))
                    {
                        return new TravelRequestResponseDto
                        {
                            Success = false,
                            Message = "Invalid flight type specified",
                            Errors = new List<string> { $"Invalid flight type: '{request.FlightType}'" }
                        };
                    }
                    flightType = parsedFlightType;
                }

                // Create travel request entity
                var travelRequest = new TravelRequest
                {
                    UserId = userId,
                    ProjectName = request.ProjectName,
                    Reason = request.Reason,
                    BookingType = bookingType,
                    FlightType = flightType,
                    AadharCard = request.AadharCard,
                    FlightDate = request.FlightDate,
                    PassportNumber = request.PassportNumber,
                    CheckinDate = request.CheckinDate,
                    DaysOfStay = request.DaysOfStay,
                    MealRequired = request.MealRequired,
                    MealPreference = request.MealPreference,
                    Status = RequestStatus.InReview, // Submit to manager for review
                    CreatedAt = DateTime.UtcNow
                };

                _context.TravelRequests.Add(travelRequest);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Travel request created successfully with ID: {travelRequest.Id}");

                if (manager != null && !string.IsNullOrEmpty(manager.Email))
                {
                    var subject = $"New Travel Request Submitted for Your Approval";
                    var message = $"Dear {manager.FirstName} {manager.LastName},<br/><br/>" +
                                  $"A new travel request has been submitted by {user.FirstName} {user.LastName} and is awaiting your approval.<br/><br/>" +
                                  $"<b>Project Name:</b> {request.ProjectName}<br/>" +
                                  $"<b>Reason for Travel:</b> {request.Reason}<br/><br/>" +
                                  "Please log in to the Travel Desk portal to review and take action on this request.<br/><br/>" +
                                  "Thank you,<br/>" +
                                  $"{user.FirstName} {user.LastName}";

                    try
                    {
                        await _emailService.SendEmailAsync(manager.Email, subject, message, user.Email);
                        _logger.LogInformation($"Email notification sent to manager {manager.Email} for new travel request {travelRequest.Id}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to send email notification to manager for new travel request {travelRequest.Id}");
                    }
                }

                return new TravelRequestResponseDto
                {
                    Success = true,
                    Message = "Travel request submitted successfully and sent to your manager for approval",
                    TravelRequest = MapToEmployeeDto(travelRequest)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating travel request for user {userId}");
                return new TravelRequestResponseDto
                {
                    Success = false,
                    Message = "Failed to submit travel request",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<EmployeeRequestDto?> GetTravelRequestByIdAsync(int requestId, string userId)
        {
            try
            {
                var request = await _context.TravelRequests
                    .Where(tr => tr.Id == requestId && tr.UserId == userId)
                    .Include(tr => tr.Documents)
                    .Include(tr => tr.BookingDocuments)
                    .FirstOrDefaultAsync();

                return request != null ? MapToEmployeeDto(request) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving travel request {requestId} for user {userId}");
                throw;
            }
        }

        public async Task<bool> UpdateTravelRequestAsync(int requestId, CreateTravelRequestDto request, string userId)
        {
            try
            {
                var existingRequest = await _context.TravelRequests
                    .FirstOrDefaultAsync(tr => tr.Id == requestId &&
                                              tr.UserId == userId &&
                                              tr.Status == RequestStatus.ReturnedToEmployee);

                if (existingRequest == null) return false;

                existingRequest.ProjectName = request.ProjectName;
                existingRequest.Reason = request.Reason;
                existingRequest.BookingType = Enum.Parse<BookingType>(request.BookingType, true);
                existingRequest.FlightType = !string.IsNullOrEmpty(request.FlightType)
                    ? Enum.Parse<FlightType>(request.FlightType, true)
                    : null;
                existingRequest.AadharCard = request.AadharCard;
                existingRequest.FlightDate = request.FlightDate;
                existingRequest.PassportNumber = request.PassportNumber;
                existingRequest.CheckinDate = request.CheckinDate;
                existingRequest.DaysOfStay = request.DaysOfStay;
                existingRequest.MealRequired = request.MealRequired;
                existingRequest.MealPreference = request.MealPreference;
                existingRequest.Status = RequestStatus.InReview; // Resubmit to manager
                existingRequest.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating travel request {requestId} for user {userId}");
                return false;
            }
        }

        public async Task<bool> CancelTravelRequestAsync(int requestId, string userId)
        {
            try
            {
                var request = await _context.TravelRequests
                    .FirstOrDefaultAsync(tr => tr.Id == requestId &&
                                              tr.UserId == userId &&
                                              (tr.Status == RequestStatus.Pending || tr.Status == RequestStatus.InReview));

                if (request == null) return false;

                request.Status = RequestStatus.Rejected;
                request.Comments = "Cancelled by user";
                request.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error cancelling travel request {requestId} for user {userId}");
                return false;
            }
        }

        public async Task<List<EmployeeRequestDto>> GetAllTravelRequestsAsync()
        {
            try
            {
                var requests = await _context.TravelRequests
                    .Include(tr => tr.User)
                    .Include(tr => tr.Documents)
                    .Include(tr => tr.BookingDocuments)
                    .OrderByDescending(tr => tr.CreatedAt)
                    .ToListAsync();

                return requests.Select(MapToEmployeeDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all travel requests");
                throw;
            }
        }

        public async Task<bool> ApproveTravelRequestAsync(int requestId, string approvedBy, string? comments)
        {
            try
            {
                var request = await _context.TravelRequests.FindAsync(requestId);
                if (request == null || request.Status != RequestStatus.InReview) return false;

                request.Status = RequestStatus.Approved;
                request.ApprovedBy = approvedBy;
                request.ApprovedAt = DateTime.UtcNow;
                request.ManagerComments = comments;
                request.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error approving travel request {requestId}");
                return false;
            }
        }

        public async Task<bool> RejectTravelRequestAsync(int requestId, string rejectedBy, string comments)
        {
            try
            {
                var request = await _context.TravelRequests.FindAsync(requestId);
                if (request == null || request.Status != RequestStatus.InReview) return false;

                request.Status = RequestStatus.Rejected;
                request.RejectedBy = rejectedBy;
                request.RejectedAt = DateTime.UtcNow;
                request.ManagerComments = comments;
                request.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error rejecting travel request {requestId}");
                return false;
            }
        }

        private static EmployeeRequestDto MapToEmployeeDto(TravelRequest request)
        {
            return new EmployeeRequestDto
            {
                Id = request.Id,
                ProjectName = request.ProjectName,
                Reason = request.Reason,
                BookingType = request.BookingType.ToString(),
                FlightType = request.FlightType?.ToString() ?? "",
                FlightDate = request.FlightDate,
                CheckinDate = request.CheckinDate,
                DaysOfStay = request.DaysOfStay,
                Status = request.Status.ToString(),
                Comments = request.Comments,
                ManagerComments = request.ManagerComments,
                TravelAdminComments = request.TravelAdminComments,
                CreatedAt = request.CreatedAt,
                UpdatedAt = request.UpdatedAt,

                Documents = request.Documents?.Select(d => new DocumentDto
                {
                    Id = d.Id,
                    FileName = d.FileName,
                    ContentType = d.ContentType ?? "",
                    FileSize = d.FileSize,
                    UploadedAt = d.UploadedAt
                }).ToList() ?? new List<DocumentDto>(),

                BookingDocuments = request.BookingDocuments?.Select(bd => new BookingDocumentDto
                {
                    Id = bd.Id,
                    FileName = bd.FileName,
                    DocumentType = bd.DocumentType,
                    UploadedBy = bd.UploadedBy,
                    UploadedAt = bd.UploadedAt,
                    FileSize = bd.FileSize,
                    Comments = bd.Comments
                }).ToList() ?? new List<BookingDocumentDto>(),

                CanEdit = request.Status == RequestStatus.ReturnedToEmployee
            };
        }

        public async Task<ActionResponse> UploadDocumentAsync(int requestId, string userId, IFormFile file)
        {
            try
            {
                var request = await _context.TravelRequests.Include(r => r.User).FirstOrDefaultAsync(r => r.Id == requestId);
                if (request == null || request.UserId != userId)
                {
                    return new ActionResponse { Success = false, Message = "Request not found or you don't have permission to upload documents to it." };
                }

                var employeeName = request.User.FirstName + " " + request.User.LastName;
                var sanitizedEmployeeName = string.Join("_", employeeName.Split(Path.GetInvalidFileNameChars()));

                var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "uploads", sanitizedEmployeeName, request.Id.ToString());
                Directory.CreateDirectory(uploadsPath);

                var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                var filePath = Path.Combine(uploadsPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var document = new TravelDocument
                {
                    TravelRequestId = requestId,
                    FileName = file.FileName,
                    FilePath = filePath,
                    ContentType = file.ContentType,
                    FileSize = file.Length,
                };

                _context.TravelDocuments.Add(document);
                await _context.SaveChangesAsync();

                return new ActionResponse
                {
                    Success = true,
                    Message = "Document uploaded successfully"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error uploading document for request {requestId}");
                return new ActionResponse { Success = false, Message = "An error occurred while uploading document" };
            }
        }
    }
}
