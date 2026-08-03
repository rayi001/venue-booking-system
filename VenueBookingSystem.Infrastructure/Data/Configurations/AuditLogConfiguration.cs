using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.ToTable("AuditLogs");

            builder.HasKey(a => a.Id);

            builder.Property(a => a.Action)
                .HasMaxLength(255)
                .IsRequired();

            builder.Property(a => a.EntityName)
                .HasMaxLength(100);

            builder.Property(a => a.IpAddress)
                .HasMaxLength(45);

            builder.Property(a => a.Details)
                .HasColumnType("text");

            builder.Property(a => a.CreatedAt)
                .HasColumnName("CreatedAt")
                .IsRequired();

            builder.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}