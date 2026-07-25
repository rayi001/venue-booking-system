using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class RefreshTokenConfiguration
        : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> entity)
        {
            entity.ToTable("RefreshTokens");


            entity.HasKey(r => r.Id);


            entity.Property(r => r.Id)
                .HasColumnType("char(36)");


            entity.Property(r => r.UserId)
                .HasColumnType("char(36)");


            entity.Property(r => r.Token)
                .HasMaxLength(500)
                .IsRequired();


            entity.Property(r => r.CreatedByIp)
                .HasMaxLength(100);


            entity.Property(r => r.CreatedAt)
                .ValueGeneratedOnAdd();


            entity.HasOne(r => r.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);


            entity.HasIndex(r => r.Token)
                .IsUnique();


            entity.HasIndex(r => r.UserId);


            entity.HasIndex(r => r.ExpiresAt);
        }
    }
}