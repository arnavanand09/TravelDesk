using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using backend.Models;

namespace backend.Data
{
    public class ApplicationDbContext : IdentityDbContext<User>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<TravelRequest> TravelRequests { get; set; }
        public DbSet<TravelDocument> TravelDocuments { get; set; }
        public DbSet<BookingDocument> BookingDocuments { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure User entity
            builder.Entity<User>(entity =>
            {
                entity.Property(e => e.FirstName).IsRequired().HasMaxLength(50);
                entity.Property(e => e.LastName).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Department).IsRequired().HasMaxLength(50);
                entity.Property(e => e.ManagerName).HasMaxLength(100);
            });

            // Configure TravelRequest entity
            builder.Entity<TravelRequest>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ProjectName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Reason).IsRequired().HasMaxLength(500);
                entity.Property(e => e.BookingType).HasConversion<string>();
                entity.Property(e => e.FlightType).HasConversion<string>();
                entity.Property(e => e.Status).HasConversion<string>();

                // Relationships
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.TravelAdmin)
                      .WithMany()
                      .HasForeignKey(e => e.TravelAdminId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(e => e.Documents)
                      .WithOne(d => d.TravelRequest)
                      .HasForeignKey(d => d.TravelRequestId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.BookingDocuments)
                      .WithOne(bd => bd.TravelRequest)
                      .HasForeignKey(bd => bd.TravelRequestId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure TravelDocument entity
            builder.Entity<TravelDocument>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
                entity.Property(e => e.FilePath).IsRequired().HasMaxLength(500);
                entity.Property(e => e.ContentType).HasMaxLength(100);
            });

            // Configure BookingDocument entity
            builder.Entity<BookingDocument>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
                entity.Property(e => e.FilePath).IsRequired().HasMaxLength(500);
                entity.Property(e => e.ContentType).HasMaxLength(100);
                entity.Property(e => e.DocumentType).IsRequired().HasMaxLength(100);

                entity.HasOne(e => e.UploadedByUser)
                      .WithMany()
                      .HasForeignKey(e => e.UploadedBy)
                      .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}
