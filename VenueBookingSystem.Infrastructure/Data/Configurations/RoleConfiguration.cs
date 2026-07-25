using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class RoleConfiguration
        : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> entity)
        {
            entity.ToTable("Roles");


            entity.HasKey(r => r.Id);


            entity.Property(r => r.Id)
                .ValueGeneratedOnAdd();


            entity.Property(r => r.Name)
                .HasMaxLength(50)
                .IsRequired();


            entity.Property(r => r.Description)
                .HasMaxLength(255);



            entity.HasIndex(r => r.Name)
                .IsUnique();



            entity.HasMany(r => r.Users)
                .WithOne(u => u.Role)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}