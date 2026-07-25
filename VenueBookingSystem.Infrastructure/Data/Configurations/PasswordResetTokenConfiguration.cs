using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class PasswordResetTokenConfiguration
        : IEntityTypeConfiguration<PasswordResetToken>
    {
        public void Configure(EntityTypeBuilder<PasswordResetToken> entity)
        {
            entity.ToTable("PasswordResetTokens");


            // Primary Key

            entity.HasKey(p => p.Id);



            // Properties

            entity.Property(p => p.Id)
                .HasColumnType("char(36)");

            entity.Property(p => p.UserId)
                .HasColumnType("char(36)");

            entity.Property(p => p.Token)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(p => p.ExpiresAt)
                .IsRequired();

            entity.Property(p => p.CreatedAt)
    .ValueGeneratedOnAdd();



            // Relationships

            entity.HasOne(p => p.User)
                .WithMany(u => u.PasswordResetTokens)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Indexes
            entity.HasIndex(p => new
            {
                p.UserId,
                p.UsedAt,
                p.ExpiresAt
            });

            entity.HasIndex(p => p.Token)
                .IsUnique();

            entity.HasIndex(p => p.UserId);

            entity.HasIndex(p => p.ExpiresAt);
        }
    }
}