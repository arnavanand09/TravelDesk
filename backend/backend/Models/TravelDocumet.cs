using System.ComponentModel.DataAnnotations;

namespace backend.Models
{
    public class TravelDocument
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

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public virtual TravelRequest TravelRequest { get; set; } = null!;
    }
}
