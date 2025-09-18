//using backend.Data;
//using backend.Models;
//using backend.Models.DTOs;
//using Microsoft.EntityFrameworkCore;

//namespace backend.Services
//{
//    public class WorkflowService : IWorkflowService
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly ILogger<WorkflowService> _logger;
//        private readonly IWebHostEnvironment _environment;

//        public WorkflowService(ApplicationDbContext context, ILogger<WorkflowService> logger, IWebHostEnvironment environment)
//        {
//            _context = context;
//            _logger = logger;
//            _environment = environment;
//        }

//        #region Employee Methods

//        public async Task<List<WorkflowRequestDto>> GetEmployeeRequestsAsync(string employeeId)
//        {
//            try
//            {
//                var requests = await _context.TravelRequests
//                    .Where(tr => tr.UserId == employeeId)
//                    .Include(tr => tr.User)
//                    .Include(tr => tr.Documents)
//                    .Include(tr => tr.BookingDocuments)
//                        .ThenInclude(bd => bd.UploadedByUser)
//                    .Include(tr => tr.ActionHistory)
//                        .ThenInclude(ah => ah.ActionByUser)
//                    .OrderByDescending(tr => tr.UpdatedAt ?? tr.CreatedAt)
//                    .ToListAsync();

//                return requests.Select(MapToWorkflowDto).ToList();
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error retrieving employee requests for {employeeId}");
//                throw;
//            }
//        }

//        public async Task<WorkflowActionResponse> CreateRequestAsync(CreateTravelRequestDto request, string employeeId)
//        {
//            try
//            {
//                // Validate enums
//                if (!Enum.TryParse<BookingType>(request.BookingType, true, out var bookingType))
//                {
//                    return new WorkflowActionResponse
//                    {
//                        Success = false,
//                        Message = "Invalid booking type",
//                        Errors = new List<string> { $"Invalid booking type: {request.BookingType}" }
//                    };
//                }

//                FlightType? flightType = null;
//                if (!string.IsNullOrEmpty(request.FlightType))
//                {
//                    if (!Enum.TryParse<FlightType>(request.FlightType, true, out var parsedFlightType))
//                    {
//                        return new WorkflowActionResponse
//                        {
//                            Success = false,
//                            Message = "Invalid flight type",
//                            Errors = new List<string> { $"Invalid flight type: {request.FlightType}" }
//                        };
//                    }
//                    flightType = parsedFlightType;
//                }

//                // Get employee details
//                var employee = await _context.Users.FindAsync(employeeId);
//                if (employee == null)
//                {
//                    return new WorkflowActionResponse
//                    {
//                        Success = false,
//                        Message = "Employee not found"
//                    };
//                }

//                // Create travel request
//                var travelRequest = new TravelRequest
//                {
//                    UserId = employeeId,
//                    ProjectName = request.ProjectName,
//                    Reason = request.Reason,
//                    BookingType = bookingType,
//                    FlightType = flightType,
//                    AadharCard = request.AadharCard,
//                    FlightDate = request.FlightDate,
//                    PassportNumber = request.PassportNumber,
//                    CheckinDate = request.CheckinDate,
//                    DaysOfStay = request.DaysOfStay,
//                    MealRequired = request.MealRequired,
//                    MealPreference = request.MealPreference,
//                    Status = RequestStatus.InManagerReview,
//                    CurrentStage = WorkflowStage.Manager,
//                    CurrentAssignee = employee.ManagerName, // Assign to manager
//                    CreatedBy = employeeId,
//                    CreatedAt = DateTime.UtcNow
//                };

//                _context.TravelRequests.Add(travelRequest);
//                await _context.SaveChangesAsync();

//                // Add action history
//                var action = new TravelRequestAction
//                {
//                    TravelRequestId = travelRequest.Id,
//                    ActionType = ActionType.SubmittedToManager,
//                    ActionBy = employeeId,
//                    ActionByRole = "Employee",
//                    ActionByName = $"{employee.FirstName} {employee.LastName}",
//                    FromStatus = RequestStatus.Pending,
//                    ToStatus = RequestStatus.InManagerReview,
//                    Comments = "Travel request submitted to manager for approval",
//                    AssignedTo = employee.ManagerName
//                };

//                _context.TravelRequestActions.Add(action);
//                await _context.SaveChangesAsync();

//                _logger.LogInformation($"Travel request {travelRequest.Id} created by employee {employeeId}");

//                return new WorkflowActionResponse
//                {
//                    Success = true,
//                    Message = "Travel request submitted successfully and sent to your manager for approval",
//                    Request = MapToWorkflowDto(travelRequest)
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error creating travel request for employee {employeeId}");
//                return new WorkflowActionResponse
//                {
//                    Success = false,
//                    Message = "Failed to create travel request",
//                    Errors = new List<string> { ex.Message }
//                };
//            }
//        }

//        public async Task<WorkflowActionResponse> UpdateRequestAsync(int requestId, CreateTravelRequestDto request, string employeeId)
//        {
//            try
//            {
//                var existingRequest = await _context.TravelRequests
//                    .FirstOrDefaultAsync(tr => tr.Id == requestId &&
//                                              tr.UserId == employeeId &&
//                                              tr.Status == RequestStatus.ReturnedToEmployee);

//                if (existingRequest == null)
//                {
//                    return new WorkflowActionResponse
//                    {
//                        Success = false,
//                        Message = "Request not found or cannot be updated"
//                    };
//                }

//                // Update request details
//                existingRequest.ProjectName = request.ProjectName;
//                existingRequest.Reason = request.Reason;
//                existingRequest.BookingType = Enum.Parse<BookingType>(request.BookingType, true);
//                existingRequest.FlightType = !string.IsNullOrEmpty(request.FlightType)
//                    ? Enum.Parse<FlightType>(request.FlightType, true)
//                    : null;
//                existingRequest.AadharCard = request.AadharCard;
//                existingRequest.FlightDate = request.FlightDate;
//                existingRequest.PassportNumber = request.PassportNumber;
//                existingRequest.CheckinDate = request.CheckinDate;
//                existingRequest.DaysOfStay = request.DaysOfStay;
//                existingRequest.MealRequired = request.MealRequired;
//                existingRequest.MealPreference = request.MealPreference;

//                // Resubmit to manager
//                existingRequest.Status = RequestStatus.InManagerReview;
//                existingRequest.CurrentStage = WorkflowStage.Manager;
//                existingRequest.UpdatedAt = DateTime.UtcNow;
//                existingRequest.UpdatedBy = employeeId;

//                var employee = await _context.Users.FindAsync(employeeId);

//                // Add action history
//                var action = new TravelRequestAction
//                {
//                    TravelRequestId = requestId,
//                    ActionType = ActionType.EmployeeUpdatedRequest,
//                    ActionBy = employeeId,
//                    ActionByRole = "Employee",
//                    ActionByName = $"{employee?.FirstName} {employee?.LastName}",
//                    FromStatus = RequestStatus.ReturnedToEmployee,
//                    ToStatus = RequestStatus.InManagerReview,
//                    Comments = "Employee updated request and resubmitted to manager",
//                    AssignedTo = employee?.ManagerName
//                };

//                _context.TravelRequestActions.Add(action);
//                await _context.SaveChangesAsync();

//                return new WorkflowActionResponse
//                {
//                    Success = true,
//                    Message = "Travel request updated and resubmitted to manager"
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error updating travel request {requestId} for employee {employeeId}");
//                return new WorkflowActionResponse
//                {
//                    Success = false,
//                    Message = "Failed to update travel request"
//                };
//            }
//        }

//        #endregion

//        #region Manager Methods

//        public async Task<List<WorkflowRequestDto>> GetManagerRequestsAsync(string managerId)
//        {
//            try
//            {
//                var manager = await _context.Users.FindAsync(managerId);
//                if (manager == null) return new List<WorkflowRequestDto>();

//                var managerName = $"{manager.FirstName} {manager.LastName}";

//                var requests = await _context.TravelRequests
//                    .Where(tr => tr.Status == RequestStatus.InManagerReview &&
//                                 tr.User.ManagerName == managerName)
//                    .Include(tr => tr.User)
//                    .Include(tr => tr.Documents)
//                    .Include(tr => tr.ActionHistory)
//                        .ThenInclude(ah => ah.ActionByUser)
//                    .OrderByDescending(tr => tr.CreatedAt)
//                    .ToListAsync();

//                return requests.Select(MapToWorkflowDto).ToList();
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error retrieving manager requests for {managerId}");
//                throw;
//            }
//        }

//        public async Task<ManagerDashboardStats> GetManagerStatsAsync(string managerId)
//        {
//            try
//            {
//                var manager = await _context.Users.FindAsync(managerId);
//                if (manager == null) return new ManagerDashboardStats();

//                var managerName = $"{manager.FirstName} {manager.LastName}";

//                var allRequests = await _context.TravelRequests
//                    .Where(tr => tr.User.ManagerName == managerName)
//                    .ToListAsync();

//                return new ManagerDashboardStats
//                {
//                    PendingRequests = allRequests.Count(r => r.Status == RequestStatus.InManagerReview),
//                    ApprovedRequests = allRequests.Count(r => r.Status == RequestStatus.Approved ||
//                                                              r.Status == RequestStatus.AssignedToTravelAdmin ||
//                                                              r.Status == RequestStatus.BookingInProgress ||
//                                                              r.Status == RequestStatus.BookingCompleted ||
//                                                              r.Status == RequestStatus.Completed),
//                    ReturnedRequests = allRequests.Count(r => r.Status == RequestStatus.ReturnedToEmployee),
//                    TotalRequests = allRequests.Count
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error retrieving manager stats for {managerId}");
//                return new ManagerDashboardStats();
//            }
//        }

//        public async Task<WorkflowActionResponse> ManagerApproveAsync(int requestId, string managerId, WorkflowActionDto dto)
//        {
//            try
//            {
//                var manager = await _context.Users.FindAsync(managerId);
//                if (manager == null)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Manager not found" };
//                }

//                var request = await _context.TravelRequests
//                    .Include(tr => tr.User)
//                    .FirstOrDefaultAsync(tr => tr.Id == requestId &&
//                                              tr.User.ManagerName == $"{manager.FirstName} {manager.LastName}" &&
//                                              tr.Status == RequestStatus.InManagerReview);

//                if (request == null)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Request not found or not available for approval" };
//                }

//                // Update request
//                request.Status = RequestStatus.Approved;
//                request.CurrentStage = WorkflowStage.TravelAdmin;
//                request.ApprovedBy = manager.Email;
//                request.ApprovedAt = DateTime.UtcNow;
//                request.ManagerComments = dto.Comments;
//                request.CurrentAssignee = null; // Will be assigned to available travel admin
//                request.UpdatedAt = DateTime.UtcNow;
//                request.UpdatedBy = managerId;

//                // Add action history
//                var action = new TravelRequestAction
//                {
//                    TravelRequestId = requestId,
//                    ActionType = ActionType.ManagerApproved,
//                    ActionBy = managerId,
//                    ActionByRole = "Manager",
//                    ActionByName = $"{manager.FirstName} {manager.LastName}",
//                    FromStatus = RequestStatus.InManagerReview,
//                    ToStatus = RequestStatus.Approved,
//                    Comments = dto.Comments
//                };

//                _context.TravelRequestActions.Add(action);
//                await _context.SaveChangesAsync();

//                return new WorkflowActionResponse
//                {
//                    Success = true,
//                    Message = "Travel request approved successfully. It will be assigned to a Travel Admin."
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error approving request {requestId} by manager {managerId}");
//                return new WorkflowActionResponse { Success = false, Message = "Error approving request" };
//            }
//        }

//        public async Task<WorkflowActionResponse> ManagerRejectAsync(int requestId, string managerId, WorkflowActionDto dto)
//        {
//            try
//            {
//                var manager = await _context.Users.FindAsync(managerId);
//                if (manager == null)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Manager not found" };
//                }

//                var request = await _context.TravelRequests
//                    .Include(tr => tr.User)
//                    .FirstOrDefaultAsync(tr => tr.Id == requestId &&
//                                              tr.User.ManagerName == $"{manager.FirstName} {manager.LastName}" &&
//                                              tr.Status == RequestStatus.InManagerReview);

//                if (request == null)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Request not found" };
//                }

//                // Update request
//                request.Status = RequestStatus.Rejected;
//                request.CurrentStage = WorkflowStage.Completed;
//                request.RejectedBy = manager.Email;
//                request.RejectedAt = DateTime.UtcNow;
//                request.ManagerComments = dto.Comments;
//                request.UpdatedAt = DateTime.UtcNow;
//                request.UpdatedBy = managerId;

//                // Add action history
//                var action = new TravelRequestAction
//                {
//                    TravelRequestId = requestId,
//                    ActionType = ActionType.ManagerRejected,
//                    ActionBy = managerId,
//                    ActionByRole = "Manager",
//                    ActionByName = $"{manager.FirstName} {manager.LastName}",
//                    FromStatus = RequestStatus.InManagerReview,
//                    ToStatus = RequestStatus.Rejected,
//                    Comments = dto.Comments
//                };

//                _context.TravelRequestActions.Add(action);
//                await _context.SaveChangesAsync();

//                return new WorkflowActionResponse
//                {
//                    Success = true,
//                    Message = "Travel request rejected. Employee has been notified."
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error rejecting request {requestId} by manager {managerId}");
//                return new WorkflowActionResponse { Success = false, Message = "Error rejecting request" };
//            }
//        }

//        public async Task<WorkflowActionResponse> ManagerReturnToEmployeeAsync(int requestId, string managerId, WorkflowActionDto dto)
//        {
//            try
//            {
//                var manager = await _context.Users.FindAsync(managerId);
//                if (manager == null)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Manager not found" };
//                }

//                var request = await _context.TravelRequests
//                    .Include(tr => tr.User)
//                    .FirstOrDefaultAsync(tr => tr.Id == requestId &&
//                                              tr.User.ManagerName == $"{manager.FirstName} {manager.LastName}" &&
//                                              tr.Status == RequestStatus.InManagerReview);

//                if (request == null)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Request not found" };
//                }

//                // Update request
//                request.Status = RequestStatus.ReturnedToEmployee;
//                request.CurrentStage = WorkflowStage.Employee;
//                request.ManagerComments = dto.Comments;
//                request.CurrentAssignee = request.UserId;
//                request.UpdatedAt = DateTime.UtcNow;
//                request.UpdatedBy = managerId;

//                // Add action history
//                var action = new TravelRequestAction
//                {
//                    TravelRequestId = requestId,
//                    ActionType = ActionType.ManagerReturnedToEmployee,
//                    ActionBy = managerId,
//                    ActionByRole = "Manager",
//                    ActionByName = $"{manager.FirstName} {manager.LastName}",
//                    FromStatus = RequestStatus.InManagerReview,
//                    ToStatus = RequestStatus.ReturnedToEmployee,
//                    Comments = dto.Comments,
//                    AssignedTo = request.UserId
//                };

//                _context.TravelRequestActions.Add(action);
//                await _context.SaveChangesAsync();

//                return new WorkflowActionResponse
//                {
//                    Success = true,
//                    Message = "Request returned to employee for modifications."
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error returning request {requestId} to employee by manager {managerId}");
//                return new WorkflowActionResponse { Success = false, Message = "Error returning request to employee" };
//            }
//        }

//        #endregion

//        #region Travel Admin Methods

//        public async Task<List<WorkflowRequestDto>> GetTravelAdminRequestsAsync(string travelAdminId)
//        {
//            try
//            {
//                var requests = await _context.TravelRequests
//                    .Where(tr => tr.TravelAdminId == travelAdminId &&
//                                 (tr.Status == RequestStatus.AssignedToTravelAdmin ||
//                                  tr.Status == RequestStatus.BookingInProgress ||
//                                  tr.Status == RequestStatus.BookingCompleted))
//                    .Include(tr => tr.User)
//                    .Include(tr => tr.Documents)
//                    .Include(tr => tr.BookingDocuments)
//                        .ThenInclude(bd => bd.UploadedByUser)
//                    .Include(tr => tr.ActionHistory)
//                        .ThenInclude(ah => ah.ActionByUser)
//                    .OrderByDescending(tr => tr.AssignedToTravelAdminAt)
//                    .ToListAsync();

//                return requests.Select(MapToWorkflowDto).ToList();
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error retrieving travel admin requests for {travelAdminId}");
//                throw;
//            }
//        }

//        public async Task<List<WorkflowRequestDto>> GetUnassignedRequestsAsync()
//        {
//            try
//            {
//                var requests = await _context.TravelRequests
//                    .Where(tr => tr.Status == RequestStatus.Approved && tr.TravelAdminId == null)
//                    .Include(tr => tr.User)
//                    .Include(tr => tr.Documents)
//                    .OrderByDescending(tr => tr.ApprovedAt)
//                    .ToListAsync();

//                return requests.Select(MapToWorkflowDto).ToList();
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error retrieving unassigned requests");
//                throw;
//            }
//        }

//        public async Task<TravelAdminDashboardStats> GetTravelAdminStatsAsync(string travelAdminId)
//        {
//            try
//            {
//                var allRequests = await _context.TravelRequests
//                    .Where(tr => tr.TravelAdminId == travelAdminId)
//                    .ToListAsync();

//                return new TravelAdminDashboardStats
//                {
//                    AssignedRequests = allRequests.Count(r => r.Status == RequestStatus.AssignedToTravelAdmin),
//                    InProgressRequests = allRequests.Count(r => r.Status == RequestStatus.BookingInProgress),
//                    CompletedRequests = allRequests.Count(r => r.Status == RequestStatus.Completed),
//                    TotalRequests = allRequests.Count
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error retrieving travel admin stats for {travelAdminId}");
//                return new TravelAdminDashboardStats();
//            }
//        }

//        public async Task<WorkflowActionResponse> TravelAdminTakeRequestAsync(int requestId, string travelAdminId, WorkflowActionDto dto)
//        {
//            try
//            {
//                var request = await _context.TravelRequests.FindAsync(requestId);
//                if (request == null || request.Status != RequestStatus.Approved)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Request not found or not available" };
//                }

//                var travelAdmin = await _context.Users.FindAsync(travelAdminId);
//                if (travelAdmin == null)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Travel Admin not found" };
//                }

//                // Update request
//                request.Status = RequestStatus.AssignedToTravelAdmin;
//                request.TravelAdminId = travelAdminId;
//                request.AssignedToTravelAdminAt = DateTime.UtcNow;
//                request.CurrentAssignee = travelAdminId;
//                request.TravelAdminComments = dto.Comments;
//                request.UpdatedAt = DateTime.UtcNow;
//                request.UpdatedBy = travelAdminId;

//                // Add action history
//                var action = new TravelRequestAction
//                {
//                    TravelRequestId = requestId,
//                    ActionType = ActionType.AssignedToTravelAdmin,
//                    ActionBy = travelAdminId,
//                    ActionByRole = "Travel Admin",
//                    ActionByName = $"{travelAdmin.FirstName} {travelAdmin.LastName}",
//                    FromStatus = RequestStatus.Approved,
//                    ToStatus = RequestStatus.AssignedToTravelAdmin,
//                    Comments = dto.Comments,
//                    AssignedTo = travelAdminId
//                };

//                _context.TravelRequestActions.Add(action);
//                await _context.SaveChangesAsync();

//                return new WorkflowActionResponse
//                {
//                    Success = true,
//                    Message = "Request assigned successfully. You can now start booking arrangements."
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error assigning request {requestId} to travel admin {travelAdminId}");
//                return new WorkflowActionResponse { Success = false, Message = "Error assigning request" };
//            }
//        }

//        public async Task<WorkflowActionResponse> TravelAdminUploadDocumentAsync(int requestId, string travelAdminId, IFormFile file, UploadDocumentDto dto)
//        {
//            try
//            {
//                var request = await _context.TravelRequests.FindAsync(requestId);
//                if (request == null || request.TravelAdminId != travelAdminId)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Request not found or not assigned to you" };
//                }

//                // Create uploads directory
//                var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads", "booking-documents");
//                Directory.CreateDirectory(uploadsPath);

//                // Generate unique filename
//                var fileName = $"{requestId}_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
//                var filePath = Path.Combine(uploadsPath, fileName);

//                // Save file
//                using (var stream = new FileStream(filePath, FileMode.Create))
//                {
//                    await file.CopyToAsync(stream);
//                }

//                var travelAdmin = await _context.Users.FindAsync(travelAdminId);

//                // Save to database
//                var document = new BookingDocument
//                {
//                    TravelRequestId = requestId,
//                    FileName = file.FileName,
//                    FilePath = filePath,
//                    ContentType = file.ContentType,
//                    FileSize = file.Length,
//                    DocumentType = dto.DocumentType,
//                    UploadedBy = travelAdminId,
//                    Comments = dto.Comments
//                };

//                _context.BookingDocuments.Add(document);

//                // Update request status if first document
//                if (request.Status == RequestStatus.AssignedToTravelAdmin)
//                {
//                    request.Status = RequestStatus.BookingInProgress;
//                    request.BookingStartedAt = DateTime.UtcNow;
//                }

//                // Add action history
//                var action = new TravelRequestAction
//                {
//                    TravelRequestId = requestId,
//                    ActionType = ActionType.DocumentUploaded,
//                    ActionBy = travelAdminId,
//                    ActionByRole = "Travel Admin",
//                    ActionByName = $"{travelAdmin?.FirstName} {travelAdmin?.LastName}",
//                    FromStatus = request.Status,
//                    ToStatus = RequestStatus.BookingInProgress,
//                    Comments = $"Uploaded {dto.DocumentType} document: {file.FileName}. {dto.Comments}"
//                };

//                _context.TravelRequestActions.Add(action);
//                request.UpdatedAt = DateTime.UtcNow;

//                await _context.SaveChangesAsync();

//                return new WorkflowActionResponse
//                {
//                    Success = true,
//                    Message = "Document uploaded successfully"
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error uploading document for request {requestId}");
//                return new WorkflowActionResponse { Success = false, Message = "Error uploading document" };
//            }
//        }

//        public async Task<WorkflowActionResponse> TravelAdminReturnToManagerAsync(int requestId, string travelAdminId, WorkflowActionDto dto)
//        {
//            try
//            {
//                var request = await _context.TravelRequests
//                    .Include(tr => tr.User)
//                    .FirstOrDefaultAsync(tr => tr.Id == requestId && tr.TravelAdminId == travelAdminId);

//                if (request == null)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Request not found" };
//                }

//                var travelAdmin = await _context.Users.FindAsync(travelAdminId);

//                // Update request
//                request.Status = RequestStatus.ReturnedToManager;
//                request.CurrentStage = WorkflowStage.Manager;
//                request.CurrentAssignee = request.User.ManagerName;
//                request.TravelAdminComments = dto.Comments;
//                request.UpdatedAt = DateTime.UtcNow;
//                request.UpdatedBy = travelAdminId;

//                // Add action history
//                var action = new TravelRequestAction
//                {
//                    TravelRequestId = requestId,
//                    ActionType = ActionType.TravelAdminReturnedToManager,
//                    ActionBy = travelAdminId,
//                    ActionByRole = "Travel Admin",
//                    ActionByName = $"{travelAdmin?.FirstName} {travelAdmin?.LastName}",
//                    FromStatus = request.Status,
//                    ToStatus = RequestStatus.ReturnedToManager,
//                    Comments = dto.Comments,
//                    AssignedTo = request.User.ManagerName
//                };

//                _context.TravelRequestActions.Add(action);
//                await _context.SaveChangesAsync();

//                return new WorkflowActionResponse
//                {
//                    Success = true,
//                    Message = "Request returned to manager successfully"
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error returning request {requestId} to manager");
//                return new WorkflowActionResponse { Success = false, Message = "Error returning request to manager" };
//            }
//        }

//        public async Task<WorkflowActionResponse> TravelAdminReturnToEmployeeAsync(int requestId, string travelAdminId, WorkflowActionDto dto)
//        {
//            try
//            {
//                var request = await _context.TravelRequests.FindAsync(requestId);
//                if (request == null || request.TravelAdminId != travelAdminId)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Request not found" };
//                }

//                var travelAdmin = await _context.Users.FindAsync(travelAdminId);

//                // Update request
//                request.Status = RequestStatus.ReturnedToEmployee;
//                request.CurrentStage = WorkflowStage.Employee;
//                request.CurrentAssignee = request.UserId;
//                request.TravelAdminComments = dto.Comments;
//                request.UpdatedAt = DateTime.UtcNow;
//                request.UpdatedBy = travelAdminId;

//                // Add action history
//                var action = new TravelRequestAction
//                {
//                    TravelRequestId = requestId,
//                    ActionType = ActionType.TravelAdminReturnedToEmployee,
//                    ActionBy = travelAdminId,
//                    ActionByRole = "Travel Admin",
//                    ActionByName = $"{travelAdmin?.FirstName} {travelAdmin?.LastName}",
//                    FromStatus = request.Status,
//                    ToStatus = RequestStatus.ReturnedToEmployee,
//                    Comments = dto.Comments,
//                    AssignedTo = request.UserId
//                };

//                _context.TravelRequestActions.Add(action);
//                await _context.SaveChangesAsync();

//                return new WorkflowActionResponse
//                {
//                    Success = true,
//                    Message = "Request returned to employee successfully"
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error returning request {requestId} to employee");
//                return new WorkflowActionResponse { Success = false, Message = "Error returning request to employee" };
//            }
//        }

//        public async Task<WorkflowActionResponse> TravelAdminCompleteRequestAsync(int requestId, string travelAdminId, WorkflowActionDto dto)
//        {
//            try
//            {
//                var request = await _context.TravelRequests.FindAsync(requestId);
//                if (request == null || request.TravelAdminId != travelAdminId)
//                {
//                    return new WorkflowActionResponse { Success = false, Message = "Request not found" };
//                }

//                var travelAdmin = await _context.Users.FindAsync(travelAdminId);

//                // Update request
//                request.Status = RequestStatus.Completed;
//                request.CurrentStage = WorkflowStage.Completed;
//                request.CompletedAt = DateTime.UtcNow;
//                request.TravelAdminComments = dto.Comments;
//                request.UpdatedAt = DateTime.UtcNow;
//                request.UpdatedBy = travelAdminId;

//                // Add action history
//                var action = new TravelRequestAction
//                {
//                    TravelRequestId = requestId,
//                    ActionType = ActionType.RequestCompleted,
//                    ActionBy = travelAdminId,
//                    ActionByRole = "Travel Admin",
//                    ActionByName = $"{travelAdmin?.FirstName} {travelAdmin?.LastName}",
//                    FromStatus = request.Status,
//                    ToStatus = RequestStatus.Completed,
//                    Comments = dto.Comments
//                };

//                _context.TravelRequestActions.Add(action);
//                await _context.SaveChangesAsync();

//                return new WorkflowActionResponse
//                {
//                    Success = true,
//                    Message = "Request completed successfully"
//                };
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error completing request {requestId}");
//                return new WorkflowActionResponse { Success = false, Message = "Error completing request" };
//            }
//        }

//        #endregion

//        #region Common Methods

//        public async Task<WorkflowRequestDto?> GetRequestDetailsAsync(int requestId, string userId)
//        {
//            try
//            {
//                var request = await _context.TravelRequests
//                    .Where(tr => tr.Id == requestId)
//                    .Include(tr => tr.User)
//                    .Include(tr => tr.Documents)
//                    .Include(tr => tr.BookingDocuments)
//                        .ThenInclude(bd => bd.UploadedByUser)
//                    .Include(tr => tr.ActionHistory)
//                        .ThenInclude(ah => ah.ActionByUser)
//                    .FirstOrDefaultAsync();

//                return request != null ? MapToWorkflowDto(request) : null;
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error retrieving request details for {requestId}");
//                throw;
//            }
//        }

//        public async Task<List<WorkflowRequestDto>> GetRequestHistoryAsync(string userId, string role)
//        {
//            try
//            {
//                IQueryable<TravelRequest> query = _context.TravelRequests.AsQueryable();

//                switch (role.ToLower())
//                {
//                    case "employee":
//                        query = query.Where(tr => tr.UserId == userId);
//                        break;
//                    case "manager":
//                        var manager = await _context.Users.FindAsync(userId);
//                        if (manager != null)
//                        {
//                            var managerName = $"{manager.FirstName} {manager.LastName}";
//                            query = query.Where(tr => tr.User.ManagerName == managerName);
//                        }
//                        break;
//                    case "travel admin":
//                        query = query.Where(tr => tr.TravelAdminId == userId);
//                        break;
//                }

//                var requests = await query
//                    .Include(tr => tr.User)
//                    .Include(tr => tr.Documents)
//                    .Include(tr => tr.BookingDocuments)
//                        .ThenInclude(bd => bd.UploadedByUser)
//                    .Include(tr => tr.ActionHistory)
//                        .ThenInclude(ah => ah.ActionByUser)
//                    .OrderByDescending(tr => tr.UpdatedAt ?? tr.CreatedAt)
//                    .ToListAsync();

//                return requests.Select(MapToWorkflowDto).ToList();
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error retrieving request history for user {userId}");
//                throw;
//            }
//        }

//        #endregion

//        #region Helper Methods

//        private static WorkflowRequestDto MapToWorkflowDto(TravelRequest request)
//        {
//            return new WorkflowRequestDto
//            {
//                Id = request.Id,
//                ProjectName = request.ProjectName,
//                Reason = request.Reason,
//                BookingType = request.BookingType.ToString(),
//                FlightType = request.FlightType?.ToString() ?? "",
//                AadharCard = request.AadharCard,
//                FlightDate = request.FlightDate,
//                PassportNumber = request.PassportNumber,
//                CheckinDate = request.CheckinDate,
//                DaysOfStay = request.DaysOfStay,
//                MealRequired = request.MealRequired,
//                MealPreference = request.MealPreference,

//                Status = request.Status.ToString(),
//                CurrentStage = request.CurrentStage.ToString(),
//                CurrentAssignee = request.CurrentAssignee,

//                Comments = request.Comments,
//                ManagerComments = request.ManagerComments,
//                TravelAdminComments = request.TravelAdminComments,

//                CreatedAt = request.CreatedAt,
//                UpdatedAt = request.UpdatedAt,
//                ApprovedAt = request.ApprovedAt,
//                CompletedAt = request.CompletedAt,

//                EmployeeName = $"{request.User?.FirstName} {request.User?.LastName}",
//                EmployeeEmail = request.User?.Email ?? "",
//                EmployeeDepartment = request.User?.Department ?? "",
//                EmployeeId = request.User?.Id ?? "",

//                ApprovedBy = request.ApprovedBy,
//                RejectedBy = request.RejectedBy,

//                Documents = request.Documents?.Select(d => new DocumentDto
//                {
//                    Id = d.Id,
//                    FileName = d.FileName,
//                    ContentType = d.ContentType ?? "",
//                    FileSize = d.FileSize,
//                    UploadedAt = d.UploadedAt
//                }).ToList() ?? new List<DocumentDto>(),

//                BookingDocuments = request.BookingDocuments?.Select(bd => new BookingDocumentDto
//                {
//                    Id = bd.Id,
//                    FileName = bd.FileName,
//                    DocumentType = bd.DocumentType,
//                    UploadedBy = bd.UploadedBy,
//                    UploadedByName = bd.UploadedByUser != null ? $"{bd.UploadedByUser.FirstName} {bd.UploadedByUser.LastName}" : "",
//                    UploadedAt = bd.UploadedAt,
//                    FileSize = bd.FileSize,
//                    Comments = bd.Comments
//                }).ToList() ?? new List<BookingDocumentDto>(),

//                ActionHistory = request.ActionHistory?.Select(ah => new ActionHistoryDto
//                {
//                    Id = ah.Id,
//                    ActionType = ah.ActionType.ToString(),
//                    ActionBy = ah.ActionBy,
//                    ActionByName = ah.ActionByName ?? "",
//                    ActionByRole = ah.ActionByRole ?? "",
//                    FromStatus = ah.FromStatus.ToString(),
//                    ToStatus = ah.ToStatus.ToString(),
//                    Comments = ah.Comments,
//                    ActionDate = ah.ActionDate
//                }).OrderByDescending(ah => ah.ActionDate).ToList() ?? new List<ActionHistoryDto>()
//            };
//        }

//        #endregion
//    }
//}
