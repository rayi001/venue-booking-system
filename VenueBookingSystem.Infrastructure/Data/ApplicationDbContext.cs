using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }


        public DbSet<User> Users => Set<User>();

        public DbSet<Role> Roles => Set<Role>();

        public DbSet<EmailVerificationToken> EmailVerificationTokens
            => Set<EmailVerificationToken>();

        public DbSet<PasswordResetToken> PasswordResetTokens
            => Set<PasswordResetToken>();

        public DbSet<PasswordResetHistory> PasswordResetHistories
            => Set<PasswordResetHistory>();

        public DbSet<RefreshToken> RefreshTokens
            => Set<RefreshToken>();

        public DbSet<Venue> Venues => Set<Venue>();

        public DbSet<Feature> Features => Set<Feature>();

        public DbSet<VenueFeature> VenueFeatures => Set<VenueFeature>();

        public DbSet<Booking> Bookings => Set<Booking>();

        public DbSet<TimetableEntry> TimetableEntries => Set<TimetableEntry>();

        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();

        public DbSet<TimetableImportRequest> TimetableImportRequests => Set<TimetableImportRequest>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);


            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(ApplicationDbContext).Assembly);
        }
    }
}