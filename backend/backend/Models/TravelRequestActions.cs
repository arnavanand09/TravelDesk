//using System.ComponentModel.DataAnnotations;

//namespace backend.Models
//{
//    public class TravelRequestAction
//    {
//        public int Id { get; set; }

//        [Required]
//        public int TravelRequestId { get; set; }

//        [Required]
//        public ActionType ActionType { get; set; }

//        [Required]
//        public string ActionBy { get; set; } = string.Empty; // User ID

//        [Required]
//        public RequestStatus FromStatus { get; set; }

//        [Required]
//        public RequestStatus ToStatus { get; set; }

//        [MaxLength(1000)]
//        public string? Comments { get; set; }

//        public string? AssignedTo { get; set; } // Who it was assigned to after this action

//        public DateTime ActionDate { get; set; } = DateTime.UtcNow;

//        // Additional metadata
//        public string? ActionByRole { get; set; } // "Employee", "Manager", "Travel Admin"
//        public string? ActionByName { get; set; } // Display name

//        // Navigation Properties
//        public virtual TravelRequest TravelRequest { get; set; } = null!;
//        public virtual User ActionByUser { get; set; } = null!;
//    }

//    public enum ActionType
//    {
//        Created,
//        SubmittedToManager,
//        ManagerApproved,
//        ManagerRejected,
//        ManagerReturnedToEmployee,
//        AssignedToTravelAdmin,
//        TravelAdminStartedBooking,
//        DocumentUploaded,
//        TravelAdminReturnedToManager,
//        TravelAdminReturnedToEmployee,
//        BookingCompleted,
//        RequestCompleted,
//        EmployeeUpdatedRequest
//    }
//}
