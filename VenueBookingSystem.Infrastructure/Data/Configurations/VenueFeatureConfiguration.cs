using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Configurations
{
    public class VenueFeatureConfiguration : IEntityTypeConfiguration<VenueFeature>
    {
        public void Configure(EntityTypeBuilder<VenueFeature> builder)
        {
            builder.ToTable("VenueFeatures");

            builder.HasKey(vf => new { vf.VenueId, vf.FeatureId });

            builder.HasOne(vf => vf.Venue)
                .WithMany(v => v.VenueFeatures)
                .HasForeignKey(vf => vf.VenueId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(vf => vf.Feature)
                .WithMany(f => f.VenueFeatures)
                .HasForeignKey(vf => vf.FeatureId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
