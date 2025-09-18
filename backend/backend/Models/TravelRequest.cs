using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
    public class TravelRequest
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string ProjectName { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;

        [Required]
        public BookingType BookingType { get; set; }

        // Flight Details
        public FlightType? FlightType { get; set; }
        public string? AadharCard { get; set; }
        public DateTime? FlightDate { get; set; }
        public string? PassportNumber { get; set; }

        // Hotel Details
        public DateTime? CheckinDate { get; set; }
        public int? DaysOfStay { get; set; }
        public bool? MealRequired { get; set; }
        public string? MealPreference { get; set; }

        // Workflow Management
        public RequestStatus Status { get; set; } = RequestStatus.Pending;
        public string? Comments { get; set; } // Latest comments
        public string? ManagerComments { get; set; }
        public string? TravelAdminComments { get; set; }

        // Manager Actions
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? RejectedBy { get; set; }
        public DateTime? RejectedAt { get; set; }

        // Travel Admin Fields
        public string? TravelAdminId { get; set; }
        public DateTime? AssignedToTravelAdminAt { get; set; }
        public DateTime? BookingStartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        // Timestamps
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        public virtual User User { get; set; } = null!;
        public virtual User? TravelAdmin { get; set; }
        public virtual List<TravelDocument> Documents { get; set; } = new();
        public virtual List<BookingDocument> BookingDocuments { get; set; } = new();
    }

    public enum BookingType
    {
        Air,
        Hotel,
        Both
    }

    public enum FlightType
    {
        Domestic,
        International
    }

    public enum RequestStatus
    {
        Pending,                    // Employee created, waiting for manager
        InReview,                   // Manager reviewing
        Approved,                   // Manager approved, available for travel admin
        AssignedToTravelAdmin,      // Travel admin took the request
        BookingInProgress,          // Travel admin working on booking
        BookingCompleted,           // Travel admin finished booking
        ReturnedToManager,          // Travel admin returned to manager
        ReturnedToEmployee,         // Returned to employee for modification
        Completed,                  // Final completed state
        Rejected                    // Rejected by manager
    }
}
