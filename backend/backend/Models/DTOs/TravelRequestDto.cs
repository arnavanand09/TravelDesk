using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTOs
{
    public class CreateTravelRequestDto
    {
        [Required(ErrorMessage = "Project name is required")]
        [StringLength(200, ErrorMessage = "Project name cannot exceed 200 characters")]
        public string ProjectName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Reason is required")]
        [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters")]
        public string Reason { get; set; } = string.Empty;

        [Required(ErrorMessage = "Booking type is required")]
        public string BookingType { get; set; } = string.Empty;

        // Flight Details
        public string? FlightType { get; set; }
        public string? AadharCard { get; set; }
        public DateTime? FlightDate { get; set; }
        public string? PassportNumber { get; set; }

        // Hotel Details
        public DateTime? CheckinDate { get; set; }
        public int? DaysOfStay { get; set; }
        public bool? MealRequired { get; set; }
        public string? MealPreference { get; set; }
    }

    public class DocumentDto
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public DateTime UploadedAt { get; set; }
    }

    public class TravelRequestResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public EmployeeRequestDto? TravelRequest { get; set; } // Changed from TravelRequestDto to EmployeeRequestDto
        public List<string> Errors { get; set; } = new();
    }
}
