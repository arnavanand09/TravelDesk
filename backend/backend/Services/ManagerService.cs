using backend.Data;
using backend.Models;
using backend.Models.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend.Services
{
    public class ManagerService : IManagerService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ManagerService> _logger;
        private readonly IEmailService _emailService;
        private readonly UserManager<User> _userManager;

        public ManagerService(ApplicationDbContext context, ILogger<ManagerService> logger, IEmailService emailService, UserManager<User> userManager)
        {
            _context = context;
            _logger = logger;
            _emailService = emailService;
            _userManager = userManager;
        }

        public async Task<List<ManagerRequestDto>> GetAssignedRequestsAsync(string managerId)
        {
            try
            {
                var manager = await _context.Users.FindAsync(managerId);
                if (manager == null) return new List<ManagerRequestDto>();

                var managerName = $"{manager.FirstName} {manager.LastName}";

                var requests = await _context.TravelRequests
                    .Where(tr => tr.Status == RequestStatus.InReview &&
                                 tr.User.ManagerName == managerName)
                    .Include(tr => tr.User)
                    .Include(tr => tr.Documents)
                    .OrderByDescending(tr => tr.CreatedAt)
                    .ToListAsync();

                return requests.Select(MapToManagerDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving assigned requests for manager {managerId}");
                throw;
            }
        }

        public async Task<List<ManagerRequestDto>> GetReturnedRequestsAsync(string managerId)
        {
            try
            {
                var manager = await _context.Users.FindAsync(managerId);
                if (manager == null) return new List<ManagerRequestDto>();

                var managerName = $"{manager.FirstName} {manager.LastName}";

                var requests = await _context.TravelRequests
                    .Where(tr => tr.Status == RequestStatus.ReturnedToManager &&
                                 tr.User.ManagerName == managerName)
                    .Include(tr => tr.User)
                    .Include(tr => tr.Documents)
                    .OrderByDescending(tr => tr.UpdatedAt)
                    .ToListAsync();

                return requests.Select(MapToManagerDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving returned requests for manager {managerId}");
                throw;
            }
        }

        public async Task<ManagerRequestDto?> GetRequestDetailsAsync(int requestId, string managerId)
        {
            try
            {
                var manager = await _context.Users.FindAsync(managerId);
                if (manager == null) return null;

                var managerName = $"{manager.FirstName} {manager.LastName}";

                var request = await _context.TravelRequests
                    .Where(tr => tr.Id == requestId &&
                                 tr.User.ManagerName == managerName)
                    .Include(tr => tr.User)
                    .Include(tr => tr.Documents)
                    .FirstOrDefaultAsync();

                return request != null ? MapToManagerDto(request) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving request details {requestId} for manager {managerId}");
                throw;
            }
        }

        public async Task<ActionResponse> ApproveRequestAsync(int requestId, string managerId, ActionDto dto)
        {
            try
            {
                var manager = await _context.Users.FindAsync(managerId);
                if (manager == null)
                {
                    return new ActionResponse { Success = false, Message = "Manager not found" };
                }

                var managerName = $"{manager.FirstName} {manager.LastName}";
                var request = await _context.TravelRequests
                    .Include(tr => tr.User) // Ensure User is included
                    .Where(tr => tr.Id == requestId &&
                                 tr.User.ManagerName == managerName &&
                                 (tr.Status == RequestStatus.InReview || tr.Status == RequestStatus.ReturnedToManager))
                    .FirstOrDefaultAsync();

                if (request == null)
                {
                    return new ActionResponse { Success = false, Message = "Request not found or not available for approval" };
                }

                // Update request
                request.Status = RequestStatus.Approved;
                request.ApprovedBy = manager.Email;
                request.ApprovedAt = DateTime.UtcNow;
                request.ManagerComments = dto.Comments;
                request.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Manager {managerId} approved travel request {requestId}");

                // Notify Travel Admins
                var travelAdmins = await _userManager.GetUsersInRoleAsync("Travel Admin");
                foreach (var admin in travelAdmins)
                {
                    if (!string.IsNullOrEmpty(admin.Email))
                    {
                        var subject = $"A New Travel Request is Awaiting Your Action";
                        var message = $"Dear {admin.FirstName} {admin.LastName},<br/><br/>" +
                                      $"A new travel request (ID: {request.Id}) for {request.User.FirstName} {request.User.LastName} has been approved by their manager and is now ready for processing.<br/><br/>" +
                                      "Please log in to the Travel Desk portal to view the details and take necessary action.<br/><br/>" +
                                      "Thank you,<br/>" +
                                      $"{manager.FirstName} {manager.LastName}";

                        try
                        {
                            await _emailService.SendEmailAsync(admin.Email, subject, message, manager.Email);
                            _logger.LogInformation($"Email notification sent to travel admin {admin.Email} for approved request {requestId}");
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"Failed to send email notification to travel admin {admin.Email} for approved request {requestId}");
                        }
                    }
                }

                return new ActionResponse
                {
                    Success = true,
                    Message = "Travel request approved successfully. It is now available for Travel Admin assignment."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error approving request {requestId} by manager {managerId}");
                return new ActionResponse { Success = false, Message = "An error occurred while approving the request" };
            }
        }

        public async Task<ActionResponse> DisapproveRequestAsync(int requestId, string managerId, ActionDto dto)
        {
            try
            {
                var manager = await _context.Users.FindAsync(managerId);
                if (manager == null)
                {
                    return new ActionResponse { Success = false, Message = "Manager not found" };
                }

                var managerName = $"{manager.FirstName} {manager.LastName}";
                var request = await _context.TravelRequests
                    .Include(tr => tr.User) // Ensure User is included
                    .Where(tr => tr.Id == requestId &&
                                 tr.User.ManagerName == managerName &&
                                 (tr.Status == RequestStatus.InReview || tr.Status == RequestStatus.ReturnedToManager)) // Modified Where clause
                    .FirstOrDefaultAsync();

                if (request == null)
                {
                    return new ActionResponse { Success = false, Message = "Request not found" };
                }

                // Update request
                request.Status = RequestStatus.Rejected;
                request.RejectedBy = manager.Email;
                request.RejectedAt = DateTime.UtcNow;
                request.ManagerComments = dto.Comments;
                request.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Manager {managerId} rejected travel request {requestId}");

                // Notify Employee
                if (request.User != null && !string.IsNullOrEmpty(request.User.Email))
                {
                    var subject = $"Your Travel Request has been Disapproved";
                    var message = $"Dear {request.User.FirstName} {request.User.LastName},<br/><br/>" +
                                  $"We regret to inform you that your travel request (ID: {request.Id}) has been disapproved by your manager.<br/><br/>" +
                                  $"<b>Manager's Comments:</b> {dto.Comments}<br/><br/>" +
                                  "If you have any questions, please contact your manager directly.<br/><br/>" +
                                  "Thank you,<br/>" +
                                  $"{manager.FirstName} {manager.LastName}";

                    try
                    {
                        await _emailService.SendEmailAsync(request.User.Email, subject, message, manager.Email);
                        _logger.LogInformation($"Email notification sent to employee {request.User.Email} for disapproved request {requestId}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to send email notification to employee for disapproved request {requestId}");
                    }
                }

                return new ActionResponse
                {
                    Success = true,
                    Message = "Travel request has been rejected. Employee has been notified."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error rejecting request {requestId} by manager {managerId}");
                return new ActionResponse { Success = false, Message = "An error occurred while rejecting the request" };
            }
        }

        public async Task<ActionResponse> ReturnToEmployeeAsync(int requestId, string managerId, ActionDto dto)
        {
            try
            {
                var manager = await _context.Users.FindAsync(managerId);
                if (manager == null)
                {
                    return new ActionResponse { Success = false, Message = "Manager not found" };
                }

                var managerName = $"{manager.FirstName} {manager.LastName}";
                var request = await _context.TravelRequests
                    .Include(tr => tr.User) // Ensure User is included
                    .Where(tr => tr.Id == requestId &&
                                 tr.User.ManagerName == managerName &&
                                 (tr.Status == RequestStatus.InReview || tr.Status == RequestStatus.ReturnedToManager)) // Modified Where clause
                    .FirstOrDefaultAsync();

                if (request == null)
                {
                    return new ActionResponse { Success = false, Message = "Request not found" };
                }

                // Return to employee for modification
                request.Status = RequestStatus.ReturnedToEmployee;
                request.ManagerComments = dto.Comments;
                request.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Manager {managerId} returned travel request {requestId} to employee");

                // Notify Employee
                if (request.User != null && !string.IsNullOrEmpty(request.User.Email))
                {
                    var subject = $"Action Required: Your Travel Request has been Returned";
                    var message = $"Dear {request.User.FirstName} {request.User.LastName},<br/><br/>" +
                                  $"Your travel request (ID: {request.Id}) has been returned by your manager for modification.<br/><br/>" +
                                  $"<b>Manager's Comments:</b> {dto.Comments}<br/><br/>" +
                                  "Please log in to the Travel Desk portal to review the comments and make the necessary changes.<br/><br/>" +
                                  "Thank you,<br/>" +
                                  $"{manager.FirstName} {manager.LastName}";

                    try
                    {
                        await _emailService.SendEmailAsync(request.User.Email, subject, message, manager.Email);
                        _logger.LogInformation($"Email notification sent to employee {request.User.Email} for returned request {requestId}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to send email notification to employee for returned request {requestId}");
                    }
                }

                return new ActionResponse
                {
                    Success = true,
                    Message = "Request has been returned to employee for modifications."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error returning request {requestId} to employee by manager {managerId}");
                return new ActionResponse { Success = false, Message = "An error occurred while returning the request to employee" };
            }
        }

        public async Task<ManagerDashboardStats> GetDashboardStatsAsync(string managerId)
        {
            try
            {
                var manager = await _context.Users.FindAsync(managerId);
                if (manager == null) return new ManagerDashboardStats();

                var managerName = $"{manager.FirstName} {manager.LastName}";
                var allRequests = await _context.TravelRequests
                    .Where(tr => tr.User.ManagerName == managerName)
                    .ToListAsync();

                return new ManagerDashboardStats
                {
                    PendingRequests = allRequests.Count(r => r.Status == RequestStatus.InReview),
                    ApprovedRequests = allRequests.Count(r => r.Status == RequestStatus.Approved ||
                                                              r.Status == RequestStatus.AssignedToTravelAdmin ||
                                                              r.Status == RequestStatus.BookingInProgress ||
                                                              r.Status == RequestStatus.BookingCompleted ||
                                                              r.Status == RequestStatus.Completed),
                    ReturnedRequests = allRequests.Count(r => r.Status == RequestStatus.ReturnedToEmployee),
                    TotalRequests = allRequests.Count
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving dashboard stats for manager {managerId}");
                return new ManagerDashboardStats();
            }
        }

        public async Task<List<ManagerRequestDto>> GetRequestHistoryAsync(string managerId)
        {
            try
            {
                var manager = await _context.Users.FindAsync(managerId);
                if (manager == null) return new List<ManagerRequestDto>();

                var managerName = $"{manager.FirstName} {manager.LastName}";
                var requests = await _context.TravelRequests
                    .Where(tr => tr.User.ManagerName == managerName)
                    .Include(tr => tr.User)
                    .Include(tr => tr.Documents)
                    .OrderByDescending(tr => tr.UpdatedAt ?? tr.CreatedAt)
                    .ToListAsync();

                return requests.Select(MapToManagerDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving request history for manager {managerId}");
                throw;
            }
        }

        private static ManagerRequestDto MapToManagerDto(TravelRequest request)
        {
            return new ManagerRequestDto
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
                Comments = request.ManagerComments ?? request.Comments ?? "",
                CreatedAt = request.CreatedAt,

                EmployeeName = $"{request.User?.FirstName} {request.User?.LastName}",
                EmployeeEmail = request.User?.Email ?? "",
                EmployeeDepartment = request.User?.Department ?? "",

                Documents = request.Documents?.Select(d => new DocumentDto
                {
                    Id = d.Id,
                    FileName = d.FileName,
                    ContentType = d.ContentType ?? "",
                    FileSize = d.FileSize,
                    UploadedAt = d.UploadedAt
                }).ToList() ?? new List<DocumentDto>()
            };
        }
    }
}