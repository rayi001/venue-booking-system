using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class TimetableEntryConfiguration : IEntityTypeConfiguration<TimetableEntry>
    {
        public void Configure(EntityTypeBuilder<TimetableEntry> builder)
        {
            builder.ToTable("TimetableEntries");

            builder.HasKey(t => t.Id);

            builder.Property(t => t.CourseCode)
                .HasMaxLength(50);

            builder.Property(t => t.LecturerName)
                .HasMaxLength(100);

            builder.HasOne(t => t.Venue)
                .WithMany(v => v.TimetableEntries)
                .HasForeignKey(t => t.VenueId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(t => new { t.VenueId, t.DayOfWeek, t.StartTime, t.EndTime });
            builder.HasIndex(t => t.CourseCode);
            builder.HasIndex(t => t.LecturerName);
        }
    }
}
