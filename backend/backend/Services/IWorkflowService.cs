//using backend.Models.DTOs;

//namespace backend.Services
//{
//    public interface IWorkflowService
//    {
//        // Employee Methods
//        Task<List<WorkflowRequestDto>> GetEmployeeRequestsAsync(string employeeId);
//        Task<WorkflowActionResponse> CreateRequestAsync(CreateTravelRequestDto request, string employeeId);
//        Task<WorkflowActionResponse> UpdateRequestAsync(int requestId, CreateTravelRequestDto request, string employeeId);

//        // Manager Methods  
//        Task<List<WorkflowRequestDto>> GetManagerRequestsAsync(string managerId);
//        Task<ManagerDashboardStats> GetManagerStatsAsync(string managerId);
//        Task<WorkflowActionResponse> ManagerApproveAsync(int requestId, string managerId, WorkflowActionDto dto);
//        Task<WorkflowActionResponse> ManagerRejectAsync(int requestId, string managerId, WorkflowActionDto dto);
//        Task<WorkflowActionResponse> ManagerReturnToEmployeeAsync(int requestId, string managerId, WorkflowActionDto dto);

//        // Travel Admin Methods
//        Task<List<WorkflowRequestDto>> GetTravelAdminRequestsAsync(string travelAdminId);
//        Task<List<WorkflowRequestDto>> GetUnassignedRequestsAsync(); // For auto-assignment
//        Task<TravelAdminDashboardStats> GetTravelAdminStatsAsync(string travelAdminId);
//        Task<WorkflowActionResponse> TravelAdminTakeRequestAsync(int requestId, string travelAdminId, WorkflowActionDto dto);
//        Task<WorkflowActionResponse> TravelAdminUploadDocumentAsync(int requestId, string travelAdminId, IFormFile file, UploadDocumentDto dto);
//        Task<WorkflowActionResponse> TravelAdminReturnToManagerAsync(int requestId, string travelAdminId, WorkflowActionDto dto);
//        Task<WorkflowActionResponse> TravelAdminReturnToEmployeeAsync(int requestId, string travelAdminId, WorkflowActionDto dto);
//        Task<WorkflowActionResponse> TravelAdminCompleteRequestAsync(int requestId, string travelAdminId, WorkflowActionDto dto);

//        // Common Methods
//        Task<WorkflowRequestDto?> GetRequestDetailsAsync(int requestId, string userId);
//        Task<List<WorkflowRequestDto>> GetRequestHistoryAsync(string userId, string role);
//    }
//}
