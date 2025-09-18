using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
    public class BookingDocument
    {
        public int Id { get; set; }

        [Required]
        public int TravelRequestId { get; set; }

        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? ContentType { get; set; }

        public long FileSize { get; set; }

        [MaxLength(100)]
        public string DocumentType { get; set; } = string.Empty; // "Ticket", "Hotel", "Visa", "Other"

        public string? UploadedBy { get; set; } // Travel Admin who uploaded

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        public string? Comments { get; set; }

        // Navigation Properties
        public virtual TravelRequest TravelRequest { get; set; } = null!;
        public virtual User? UploadedByUser { get; set; }
    }
}
