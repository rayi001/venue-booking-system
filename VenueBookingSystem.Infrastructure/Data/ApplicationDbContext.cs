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

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);


            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(ApplicationDbContext).Assembly);
        }
    }
}