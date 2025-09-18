//using System.ComponentModel.DataAnnotations;

//namespace backend.Models.DTOs
//{
//    // Shared DTOs used across Employee, Manager, and Travel Admin

//    public class WorkflowRequestDto
//    {
//        public int Id { get; set; }
//        public string ProjectName { get; set; } = string.Empty;
//        public string Reason { get; set; } = string.Empty;
//        public string BookingType { get; set; } = string.Empty;
//        public string FlightType { get; set; } = string.Empty;
//        public string? AadharCard { get; set; }
//        public DateTime? FlightDate { get; set; }
//        public string? PassportNumber { get; set; }
//        public DateTime? CheckinDate { get; set; }
//        public int? DaysOfStay { get; set; }
//        public bool? MealRequired { get; set; }
//        public string? MealPreference { get; set; }

//        // Workflow Info
//        public string Status { get; set; } = string.Empty;
//        public string CurrentStage { get; set; } = string.Empty;
//        public string? CurrentAssignee { get; set; }

//        // Comments
//        public string? Comments { get; set; }
//        public string? ManagerComments { get; set; }
//        public string? TravelAdminComments { get; set; }

//        // Timestamps
//        public DateTime CreatedAt { get; set; }
//        public DateTime? UpdatedAt { get; set; }
//        public DateTime? ApprovedAt { get; set; }
//        public DateTime? CompletedAt { get; set; }

//        // Employee Details
//        public string EmployeeName { get; set; } = string.Empty;
//        public string EmployeeEmail { get; set; } = string.Empty;
//        public string EmployeeDepartment { get; set; } = string.Empty;
//        public string EmployeeId { get; set; } = string.Empty;

//        // Manager Details
//        public string? ApprovedBy { get; set; }
//        public string? RejectedBy { get; set; }

//        // Documents
//        public List<DocumentDto> Documents { get; set; } = new();
//        public List<BookingDocumentDto> BookingDocuments { get; set; } = new();
//        public List<ActionHistoryDto> ActionHistory { get; set; } = new();
//    }

//    public class BookingDocumentDto
//    {
//        public int Id { get; set; }
//        public string FileName { get; set; } = string.Empty;
//        public string DocumentType { get; set; } = string.Empty;
//        public string? UploadedBy { get; set; }
//        public string? UploadedByName { get; set; }
//        public DateTime UploadedAt { get; set; }
//        public long FileSize { get; set; }
//        public string? Comments { get; set; }
//    }

//    public class ActionHistoryDto
//    {
//        public int Id { get; set; }
//        public string ActionType { get; set; } = string.Empty;
//        public string ActionBy { get; set; } = string.Empty;
//        public string ActionByName { get; set; } = string.Empty;
//        public string ActionByRole { get; set; } = string.Empty;
//        public string FromStatus { get; set; } = string.Empty;
//        public string ToStatus { get; set; } = string.Empty;
//        public string? Comments { get; set; }
//        public DateTime ActionDate { get; set; }
//    }

//    // Action DTOs
//    public class WorkflowActionDto
//    {
//        [Required(ErrorMessage = "Comments are required")]
//        [StringLength(1000, ErrorMessage = "Comments cannot exceed 1000 characters")]
//        public string Comments { get; set; } = string.Empty;
//    }

//    public class UploadDocumentDto
//    {
//        [Required(ErrorMessage = "Document type is required")]
//        public string DocumentType { get; set; } = string.Empty; // "Ticket", "Hotel", "Visa", "Other"

//        public string? Comments { get; set; }
//    }

//    public class WorkflowActionResponse
//    {
//        public bool Success { get; set; }
//        public string Message { get; set; } = string.Empty;
//        public List<string> Errors { get; set; } = new();
//        public WorkflowRequestDto? Request { get; set; }
//    }

//    // Dashboard Stats
//    public class ManagerDashboardStats
//    {
//        public int PendingRequests { get; set; }
//        public int ApprovedRequests { get; set; }
//        public int ReturnedRequests { get; set; }
//        public int TotalRequests { get; set; }
//    }

//    public class TravelAdminDashboardStats
//    {
//        public int AssignedRequests { get; set; }
//        public int InProgressRequests { get; set; }
//        public int CompletedRequests { get; set; }
//        public int TotalRequests { get; set; }
//    }
//}
