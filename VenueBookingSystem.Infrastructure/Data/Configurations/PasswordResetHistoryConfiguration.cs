using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class PasswordResetHistoryConfiguration
        : IEntityTypeConfiguration<PasswordResetHistory>
    {
        public void Configure(EntityTypeBuilder<PasswordResetHistory> entity)
        {
            entity.ToTable("PasswordResetHistory");


            // Primary Key

            entity.HasKey(p => p.Id);



            // Properties

            entity.Property(p => p.Id)
                .HasColumnType("char(36)");

            entity.Property(p => p.UserId)
                .HasColumnType("char(36)");

            entity.Property(p => p.ResetBy)
                .HasColumnType("char(36)");

            entity.Property(p => p.ResetMethod)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(p => p.Notes)
                .HasColumnType("text");



            // Relationships

            entity.HasOne(p => p.User)
                .WithMany(u => u.PasswordResetHistories)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);


            entity.HasOne(p => p.ResetByUser)
                .WithMany(u => u.PasswordResetsPerformed)
                .HasForeignKey(p => p.ResetBy)
                .OnDelete(DeleteBehavior.SetNull);



            // Indexes

            entity.HasIndex(p => p.UserId);

            entity.HasIndex(p => p.ResetAt);

            entity.HasIndex(p => p.ResetBy);


            // Defaults
            entity.Property(p => p.ResetAt)
                .ValueGeneratedOnAdd();
        }
    }
}