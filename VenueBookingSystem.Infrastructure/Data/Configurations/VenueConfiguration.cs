using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class VenueConfiguration : IEntityTypeConfiguration<Venue>
    {
        public void Configure(EntityTypeBuilder<Venue> builder)
        {
            builder.ToTable("Venues");

            builder.HasKey(v => v.Id);

            builder.Property(v => v.Name)
                .HasMaxLength(150)
                .IsRequired();

            builder.Property(v => v.Code)
                .HasMaxLength(50);

            builder.Property(v => v.Location)
                .HasMaxLength(150);

            builder.Property(v => v.Type)
                .HasMaxLength(50);

            builder.HasIndex(v => v.Name)
                .IsUnique();

            builder.HasIndex(v => v.Code)
                .IsUnique();
        }
    }
}
