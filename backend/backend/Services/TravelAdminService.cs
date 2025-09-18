using backend.Data;
using backend.Models;
using backend.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace backend.Services
{
    public class TravelAdminService : ITravelAdminService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<TravelAdminService> _logger;
        private readonly IWebHostEnvironment _environment;
        private readonly IEmailService _emailService;


        public TravelAdminService(ApplicationDbContext context, ILogger<TravelAdminService> logger,
            IWebHostEnvironment environment, IEmailService emailService)
        {
            _context = context;
            _logger = logger;
            _environment = environment;
            _emailService = emailService;
        }

        public async Task<List<TravelAdminRequestDto>> GetUnassignedRequestsAsync()
        {
            try
            {
                var requests = await _context.TravelRequests
                    .Where(tr => tr.Status == RequestStatus.Approved && tr.TravelAdminId == null)
                    .Include(tr => tr.User)
                    .Include(tr => tr.Documents)
                    .OrderByDescending(tr => tr.ApprovedAt)
                    .ToListAsync();

                return requests.Select(MapToTravelAdminDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving unassigned requests");
                throw;
            }
        }

        public async Task<List<TravelAdminRequestDto>> GetMyRequestsAsync(string travelAdminId)
        {
            try
            {
                var requests = await _context.TravelRequests
                    .Where(tr => tr.TravelAdminId == travelAdminId &&
                                 (tr.Status == RequestStatus.AssignedToTravelAdmin ||
                                  tr.Status == RequestStatus.BookingInProgress ||
                                  tr.Status == RequestStatus.BookingCompleted ||
                                  tr.Status == RequestStatus.Completed))
                    .Include(tr => tr.User)
                    .Include(tr => tr.Documents)
                    .Include(tr => tr.BookingDocuments)
                    .OrderByDescending(tr => tr.AssignedToTravelAdminAt)
                    .ToListAsync();

                return requests.Select(MapToTravelAdminDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving requests for travel admin {travelAdminId}");
                throw;
            }
        }

        public async Task<TravelAdminRequestDto?> GetRequestDetailsAsync(int requestId)
        {
            try
            {
                var request = await _context.TravelRequests
                    .Where(tr => tr.Id == requestId)
                    .Include(tr => tr.User)
                    .Include(tr => tr.Documents)
                    .Include(tr => tr.BookingDocuments)
                    .FirstOrDefaultAsync();

                return request != null ? MapToTravelAdminDto(request) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving request details for {requestId}");
                throw;
            }
        }

        public async Task<ActionResponse> TakeRequestAsync(int requestId, string travelAdminId, ActionDto dto)
        {
            try
            {
                var request = await _context.TravelRequests.FindAsync(requestId);
                if (request == null || request.Status != RequestStatus.Approved)
                {
                    return new ActionResponse { Success = false, Message = "Request not found or not available" };
                }

                // Assign to travel admin
                request.Status = RequestStatus.AssignedToTravelAdmin;
                request.TravelAdminId = travelAdminId;
                request.AssignedToTravelAdminAt = DateTime.UtcNow;
                request.TravelAdminComments = dto.Comments;
                request.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Travel admin {travelAdminId} took request {requestId}");

                return new ActionResponse
                {
                    Success = true,
                    Message = "Request assigned successfully. You can now start booking arrangements."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error taking request {requestId} by travel admin {travelAdminId}");
                return new ActionResponse { Success = false, Message = "An error occurred while taking the request" };
            }
        }

        public async Task<ActionResponse> UploadDocumentAsync(int requestId, string travelAdminId,
            IFormFile file, UploadDocumentDto dto)
        {
            try
            {
                var request = await _context.TravelRequests.Include(r => r.User).FirstOrDefaultAsync(r => r.Id == requestId);
                if (request == null || request.TravelAdminId != travelAdminId)
                {
                    return new ActionResponse { Success = false, Message = "Request not found or not assigned to you" };
                }

                var employeeName = request.User.FirstName + " " + request.User.LastName;
                var sanitizedEmployeeName = string.Join("_", employeeName.Split(Path.GetInvalidFileNameChars()));

                // Create uploads directory
                var uploadsPath = Path.Combine(_environment.ContentRootPath, "uploads", sanitizedEmployeeName, request.Id.ToString());
                Directory.CreateDirectory(uploadsPath);

                // Generate unique filename
                var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                var filePath = Path.Combine(uploadsPath, fileName);

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Save to database
                var document = new BookingDocument
                {
                    TravelRequestId = requestId,
                    FileName = file.FileName,
                    FilePath = filePath,
                    ContentType = file.ContentType,
                    FileSize = file.Length,
                    DocumentType = dto.DocumentType,
                    UploadedBy = travelAdminId,
                    Comments = dto.Comments
                };

                _context.BookingDocuments.Add(document);

                // Update request status if first document
                if (request.Status == RequestStatus.AssignedToTravelAdmin)
                {
                    request.Status = RequestStatus.BookingInProgress;
                    request.BookingStartedAt = DateTime.UtcNow;
                }

                request.UpdatedAt = DateTime.UtcNow;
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

        public async Task<ActionResponse> ReturnToManagerAsync(int requestId, string travelAdminId, ActionDto dto)
        {
            try
            {
                _logger.LogInformation($"Attempting to return request {requestId} to manager by travel admin {travelAdminId}");
                var request = await _context.TravelRequests
                    .Include(tr => tr.User)
                    .FirstOrDefaultAsync(tr => tr.Id == requestId && tr.TravelAdminId == travelAdminId);

                if (request == null)
                {
                    _logger.LogWarning($"Request {requestId} not found or not assigned to travel admin {travelAdminId}");
                    return new ActionResponse { Success = false, Message = "Request not found or not assigned to you" };
                }

                _logger.LogInformation($"Request {requestId} found. Current Status: {request.Status}, Assigned Travel Admin: {request.TravelAdminId}");

                var travelAdmin = await _context.Users.FindAsync(travelAdminId);

                var manager = await _context.Users.FirstOrDefaultAsync(u => u.FirstName + " " + u.LastName == request.User.ManagerName);

                var managerEmail = manager?.Email;
                if (string.IsNullOrEmpty(managerEmail))
                {
                    _logger.LogWarning($"Manager email not found for request {requestId}");
                    // Decide if this is a critical error. For now, we'll proceed without sending an email.
                }

                // Return to manager
                request.Status = RequestStatus.ReturnedToManager;
                request.TravelAdminComments = dto.Comments;
                request.TravelAdminId = null; // Clear assignment so it shows up in manager's dashboard
                request.AssignedToTravelAdminAt = null; // Clear assignment timestamp
                request.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Request {requestId} successfully returned to manager.");

                // Send email notification
                if (!string.IsNullOrEmpty(managerEmail))
                {
                    var subject = $"Travel Request {request.Id} Returned for Review";
                    var message = $"Dear {request.User.ManagerName},<br/><br/>" +
                                  $"The travel request for {request.User.FirstName} {request.User.LastName} (ID: {request.Id}) has been returned to you by the travel admin for your review.<br/><br/>" +
                                  $"<b>TravelAdmin Comments:</b> {dto.Comments}<br/><br/>" +
                                  "Please log in to the Travel Desk portal to take further action.<br/><br/>" +
                                  "Thank you,<br/>" +
                                  "The Travel Desk Team";

                    try
                    {
                        await _emailService.SendEmailAsync(managerEmail, subject, message, travelAdmin?.Email);
                        _logger.LogInformation($"Email notification sent to manager {managerEmail} for request {requestId}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to send email notification to manager for request {requestId}");
                        // Non-critical error, so we don't want to fail the whole operation
                    }
                }

                return new ActionResponse
                {
                    Success = true,
                    Message = "Request returned to manager successfully"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error returning request {requestId} to manager");
                return new ActionResponse { Success = false, Message = "Error returning request to manager" };
            }
        }

        public async Task<ActionResponse> ReturnToEmployeeAsync(int requestId, string travelAdminId, ActionDto dto)
        {
            try
            {
                var request = await _context.TravelRequests
                    .Include(tr => tr.User)
                    .FirstOrDefaultAsync(tr => tr.Id == requestId && tr.TravelAdminId == travelAdminId);

                if (request == null)
                {
                    return new ActionResponse { Success = false, Message = "Request not found" };
                }

                var travelAdmin = await _context.Users.FindAsync(travelAdminId);

                var employeeEmail = request.User?.Email;
                if (string.IsNullOrEmpty(employeeEmail))
                {
                    _logger.LogWarning($"Employee email not found for request {requestId}");
                }

                // Return to employee
                request.Status = RequestStatus.ReturnedToEmployee;
                request.TravelAdminComments = dto.Comments;
                request.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                // Send email notification
                if (!string.IsNullOrEmpty(employeeEmail))
                {
                    var subject = $"Action Required: Your Travel Request {request.Id} has been returned";
                    var message = $"Dear {request.User.FirstName} {request.User.LastName},<br/><br/>" +
                                  $"Your travel request (ID: {request.Id}) has been returned by the travel admin.<br/><br/>" +
                                  $"<b>Admin Comments:</b> {dto.Comments}<br/><br/>" +
                                  "Please log in to the Travel Desk portal to review the comments and take necessary action.<br/><br/>" +
                                  "Thank you,<br/>" +
                                  "The Travel Desk Team";

                    try
                    {
                        await _emailService.SendEmailAsync(employeeEmail, subject, message, travelAdmin?.Email);
                        _logger.LogInformation($"Email notification sent to employee {employeeEmail} for request {requestId}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to send email notification to employee for request {requestId}");
                    }
                }

                return new ActionResponse
                {
                    Success = true,
                    Message = "Request returned to employee successfully"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error returning request {requestId} to employee");
                return new ActionResponse { Success = false, Message = "Error returning request to employee" };
            }
        }

        public async Task<ActionResponse> CompleteRequestAsync(int requestId, string travelAdminId, ActionDto dto)
        {
            _logger.LogInformation($"CompleteRequestAsync started for requestId: {requestId}, travelAdminId: {travelAdminId}");
            try
            {
                var request = await _context.TravelRequests
                    .Include(tr => tr.User)
                    .Include(tr => tr.BookingDocuments)
                    .FirstOrDefaultAsync(tr => tr.Id == requestId && tr.TravelAdminId == travelAdminId);

                if (request == null)
                {
                    _logger.LogWarning($"Request not found for requestId: {requestId}, travelAdminId: {travelAdminId}");
                    return new ActionResponse { Success = false, Message = "Request not found or not assigned to you" };
                }

                _logger.LogInformation($"Request found. Status: {request.Status}");

                // Complete request
                request.Status = RequestStatus.Completed;
                request.CompletedAt = DateTime.UtcNow;
                request.TravelAdminComments = dto.Comments;
                request.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Travel admin {travelAdminId} completed travel request {requestId}");

                // Send email to employee with booking documents
                _logger.LogInformation($"Attempting to send email for completed request {requestId}");
                if (request.User != null)
                {
                    _logger.LogInformation($"User found: {request.User.Email}");
                }
                else
                {
                    _logger.LogWarning("User is null");
                }
                _logger.LogInformation($"Request BookingDocuments count: {request.BookingDocuments?.Count ?? 0}");


                if (request.User != null && !string.IsNullOrEmpty(request.User.Email))
                {
                    var employeeEmail = request.User.Email;
                    var subject = $"Travel Request {request.Id} Completed - Your Booking Documents Are Attached";
                    var message = $"Dear {request.User.FirstName} {request.User.LastName},<br/><br/>" +
                                  $"Your travel request (ID: {request.Id}) for {request.ProjectName} has been successfully completed by the travel admin.<br/><br/>" +
                                  "Your booking documents (tickets, hotel confirmations, etc.) are attached to this email.<br/><br/>" +
                                  $"<b>Travel Admin Comments:</b> {dto.Comments}<br/><br/>" +
                                  "Thank you,<br/>" +
                                  "The Travel Desk Team";

                    var attachmentPaths = request.BookingDocuments.Select(bd => bd.FilePath).ToList();
                    _logger.LogInformation($"Attachment paths: {string.Join(", ", attachmentPaths)}");

                    try
                    {
                        await _emailService.SendEmailAsync(employeeEmail, subject, message, null, attachmentPaths);
                        _logger.LogInformation($"Email notification with documents sent to employee {employeeEmail} for completed request {requestId}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to send email notification with documents to employee for completed request {requestId}");
                    }
                }
                else
                {
                    _logger.LogWarning($"Email not sent for request {requestId}: Employee user or email is missing.");
                }

                return new ActionResponse
                {
                    Success = true,
                    Message = "Request completed successfully"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error completing request {requestId}");
                return new ActionResponse { Success = false, Message = "Error completing request" };
            }
        }

        public async Task<TravelAdminDashboardStats> GetDashboardStatsAsync(string travelAdminId)
        {
            try
            {
                var unassignedCount = await _context.TravelRequests
                    .CountAsync(tr => tr.Status == RequestStatus.Approved && tr.TravelAdminId == null);

                var myRequests = await _context.TravelRequests
                    .Where(tr => tr.TravelAdminId == travelAdminId)
                    .ToListAsync();

                return new TravelAdminDashboardStats
                {
                    UnassignedRequests = unassignedCount,
                    AssignedRequests = myRequests.Count(r => r.Status == RequestStatus.AssignedToTravelAdmin),
                    InProgressRequests = myRequests.Count(r => r.Status == RequestStatus.BookingInProgress),
                    CompletedRequests = myRequests.Count(r => r.Status == RequestStatus.Completed),
                    TotalRequests = myRequests.Count
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving stats for travel admin {travelAdminId}");
                return new TravelAdminDashboardStats();
            }
        }

        private static TravelAdminRequestDto MapToTravelAdminDto(TravelRequest request)
        {
            return new TravelAdminRequestDto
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
                AssignedToTravelAdminAt = request.AssignedToTravelAdminAt,

                EmployeeName = $"{request.User?.FirstName} {request.User?.LastName}",
                EmployeeEmail = request.User?.Email ?? "",
                EmployeeDepartment = request.User?.Department ?? "",
                ManagerName = request.User?.ManagerName ?? "",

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
                }).ToList() ?? new List<BookingDocumentDto>()
            };
        }

        public async Task<List<TravelAdminRequestDto>> GetHistoryRequestsAsync()
        {
            try
            {
                var requests = await _context.TravelRequests
                    .Where(tr => tr.Status == RequestStatus.Completed)
                    .Include(tr => tr.User)
                    .OrderByDescending(tr => tr.CompletedAt)
                    .ToListAsync();

                return requests.Select(MapToTravelAdminDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving history requests");
                throw;
            }
        }
    }
}
