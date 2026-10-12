using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class BookingConfiguration : IEntityTypeConfiguration<Booking>
    {
        public void Configure(EntityTypeBuilder<Booking> builder)
        {
            builder.ToTable("Bookings");

            builder.HasKey(b => b.Id);

            builder.Property(b => b.Purpose)
                .HasMaxLength(255);

            builder.Property(b => b.Status)
                .HasMaxLength(50);

            builder.HasOne(b => b.User)
                .WithMany()
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(b => b.Venue)
                .WithMany(v => v.Bookings)
                .HasForeignKey(b => b.VenueId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(b => new { b.VenueId, b.Status, b.StartTime, b.EndTime });
            builder.HasIndex(b => new { b.UserId, b.StartTime });
            builder.HasIndex(b => b.Status);
        }
    }
}
