using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> entity)
        {
            entity.ToTable("Users");

            entity.HasKey(u => u.Id);

            entity.Property(u => u.Id)
                .HasColumnType("char(36)");

            entity.Property(u => u.Email)
                .HasMaxLength(255)
                .IsRequired();

            entity.HasIndex(u => u.Email)
                .IsUnique();

            entity.Property(u => u.PasswordHash)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(u => u.FirstName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(u => u.LastName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(u => u.VerifiedBy)
                .HasColumnType("char(36)");

            entity.Property(u => u.IsEmailVerified)
                .HasDefaultValue(false);

            entity.Property(u => u.MustChangePassword)
                .HasDefaultValue(false);

            entity.Property(u => u.IsActive)
                .HasDefaultValue(true);

            entity.Property(u => u.FailedLoginAttempts)
                .HasDefaultValue(0);

            entity.Property(u => u.CreatedAt)
    .ValueGeneratedOnAdd();

            entity.Property(u => u.UpdatedAt);
                

            entity.HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(u => u.VerifiedByUser)
                .WithMany(u => u.VerifiedUsers)
                .HasForeignKey(u => u.VerifiedBy)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}