//using System.ComponentModel.DataAnnotations;

//namespace backend.Models.DTOs
//{
//    public class ManagerRequestDto
//    {
//        public int Id { get; set; }
//        public string ProjectName { get; set; } = string.Empty;
//        public string Reason { get; set; } = string.Empty;
//        public string BookingType { get; set; } = string.Empty;
//        public string FlightType { get; set; } = string.Empty;
//        public DateTime? FlightDate { get; set; }
//        public DateTime? CheckinDate { get; set; }
//        public int? DaysOfStay { get; set; }
//        public string Status { get; set; } = string.Empty;
//        public string Comments { get; set; } = string.Empty;
//        public DateTime CreatedAt { get; set; }

//        // Employee Details
//        public string EmployeeName { get; set; } = string.Empty;
//        public string EmployeeEmail { get; set; } = string.Empty;
//        public string EmployeeDepartment { get; set; } = string.Empty;
//        public string EmployeeId { get; set; } = string.Empty;

//        public List<DocumentDto> Documents { get; set; } = new();
//    }

//    public class ManagerActionDto
//    {
//        [Required(ErrorMessage = "Comments are required")]
//        [StringLength(1000, ErrorMessage = "Comments cannot exceed 1000 characters")]
//        public string Comments { get; set; } = string.Empty;
//    }

//    public class ManagerActionResponse
//    {
//        public bool Success { get; set; }
//        public string Message { get; set; } = string.Empty;
//        public List<string> Errors { get; set; } = new();
//    }

//    public class ManagerDashboardStats
//    {
//        public int PendingRequests { get; set; }
//        public int ApprovedRequests { get; set; }
//        public int ReturnedRequests { get; set; }
//        public int TotalRequests { get; set; }
//    }
//}
