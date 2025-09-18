using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTOs
{
    // Employee DTOs
    public class EmployeeRequestDto
    {
        public int Id { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string BookingType { get; set; } = string.Empty;
        public string FlightType { get; set; } = string.Empty;
        public DateTime? FlightDate { get; set; }
        public DateTime? CheckinDate { get; set; }
        public int? DaysOfStay { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Comments { get; set; }
        public string? ManagerComments { get; set; }
        public string? TravelAdminComments { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<DocumentDto> Documents { get; set; } = new();
        public List<BookingDocumentDto> BookingDocuments { get; set; } = new();
        public bool CanEdit { get; set; } // Can employee edit this request?
    }

    // Manager DTOs  
    public class ManagerRequestDto
    {
        public int Id { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string BookingType { get; set; } = string.Empty;
        public string FlightType { get; set; } = string.Empty;
        public DateTime? FlightDate { get; set; }
        public DateTime? CheckinDate { get; set; }
        public int? DaysOfStay { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Comments { get; set; }
        public DateTime CreatedAt { get; set; }

        // Employee Details
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeEmail { get; set; } = string.Empty;
        public string EmployeeDepartment { get; set; } = string.Empty;

        public List<DocumentDto> Documents { get; set; } = new();
    }

    public class ManagerDashboardStats
    {
        public int PendingRequests { get; set; }
        public int ApprovedRequests { get; set; }
        public int ReturnedRequests { get; set; }
        public int TotalRequests { get; set; }
    }

    // Travel Admin DTOs
    public class TravelAdminRequestDto
    {
        public int Id { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string BookingType { get; set; } = string.Empty;
        public string FlightType { get; set; } = string.Empty;
        public DateTime? FlightDate { get; set; }
        public DateTime? CheckinDate { get; set; }
        public int? DaysOfStay { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Comments { get; set; }
        public string? ManagerComments { get; set; }
        public string? TravelAdminComments { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? AssignedToTravelAdminAt { get; set; }

        // Employee Details
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeEmail { get; set; } = string.Empty;
        public string EmployeeDepartment { get; set; } = string.Empty;
        public string ManagerName { get; set; } = string.Empty; // Added ManagerName

        public List<DocumentDto> Documents { get; set; } = new();
        public List<BookingDocumentDto> BookingDocuments { get; set; } = new();
    }

    public class TravelAdminDashboardStats
    {
        public int UnassignedRequests { get; set; }
        public int AssignedRequests { get; set; }
        public int InProgressRequests { get; set; }
        public int CompletedRequests { get; set; }
        public int TotalRequests { get; set; }
    }

    // Shared DTOs
    public class BookingDocumentDto
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string DocumentType { get; set; } = string.Empty;
        public string? UploadedBy { get; set; }
        public DateTime UploadedAt { get; set; }
        public long FileSize { get; set; }
        public string? Comments { get; set; }
    }

    // Action DTOs
    public class ActionDto
    {
        [Required(ErrorMessage = "Comments are required")]
        [StringLength(1000, ErrorMessage = "Comments cannot exceed 1000 characters")]
        public string Comments { get; set; } = string.Empty;
    }

    public class UploadDocumentDto
    {
        [Required(ErrorMessage = "Document type is required")]
        public string DocumentType { get; set; } = string.Empty; // "Ticket", "Hotel", "Visa", "Other"

        public string? Comments { get; set; }
    }

    // Response DTOs
    public class ActionResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<string> Errors { get; set; } = new();
    }
}
