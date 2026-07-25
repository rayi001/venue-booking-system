using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class EmailVerificationTokenConfiguration
        : IEntityTypeConfiguration<EmailVerificationToken>
    {
        public void Configure(EntityTypeBuilder<EmailVerificationToken> entity)
        {
            entity.ToTable("EmailVerificationTokens");


            // Primary Key

            entity.HasKey(e => e.Id);



            // Properties

            entity.Property(e => e.Id)
                .HasColumnType("char(36)");

            entity.Property(e => e.UserId)
                .HasColumnType("char(36)");

            entity.Property(e => e.Token)
                .HasMaxLength(255)
                .IsRequired();



            // Indexes

            entity.HasIndex(e => e.Token)
                .IsUnique();

            entity.HasIndex(e => e.UserId);

            entity.HasIndex(e => e.ExpiresAt);

            entity.HasIndex(e => new
            {
                e.UserId,
                e.UsedAt,
                e.ExpiresAt
            });


            // Relationships

            entity.HasOne(e => e.User)
                .WithMany(u => u.EmailVerificationTokens)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);



            // Defaults

            entity.Property(e => e.CreatedAt)
     .ValueGeneratedOnAdd();
        }
    }
}