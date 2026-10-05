using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class TimetableImportRequestConfiguration : IEntityTypeConfiguration<TimetableImportRequest>
    {
        public void Configure(EntityTypeBuilder<TimetableImportRequest> builder)
        {
            builder.ToTable("TimetableImportRequests");

            builder.HasKey(r => r.Id);

            builder.Property(r => r.RequestType)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(r => r.FileName)
                .HasMaxLength(255)
                .IsRequired();

            builder.Property(r => r.Status)
                .HasMaxLength(50)
                .IsRequired();

            builder.HasOne(r => r.Lecturer)
                .WithMany()
                .HasForeignKey(r => r.LecturerId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
