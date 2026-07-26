using System;

namespace VenueBookingSystem.Domain.Entities
{
    public class User
    {
        public Guid Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }


        // Role relationship

        public int RoleId { get; set; }

        public Role Role { get; set; } = null!;


        // Email verification

        public bool IsEmailVerified { get; set; }

        public Guid? VerifiedBy { get; set; }

        public User? VerifiedByUser { get; set; }

        public ICollection<User> VerifiedUsers { get; set; }
            = new List<User>();

        public DateTime? VerifiedAt { get; set; }


        // Password management

        public bool MustChangePassword { get; set; }

        public DateTime? PasswordChangedAt { get; set; }


        // Account status

        public bool IsActive { get; set; }


        // Security

        public int FailedLoginAttempts { get; set; }

        public DateTime? LockoutEnd { get; set; }

        public DateTime? LastLoginAt { get; set; }


        // Audit

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }


        // Navigation collections

        public ICollection<EmailVerificationToken> EmailVerificationTokens { get; set; }
            = new List<EmailVerificationToken>();

        public ICollection<PasswordResetToken> PasswordResetTokens { get; set; }
            = new List<PasswordResetToken>();

        public ICollection<PasswordResetHistory> PasswordResetHistories { get; set; }
            = new List<PasswordResetHistory>();

        public ICollection<PasswordResetHistory> PasswordResetsPerformed { get; set; }
            = new List<PasswordResetHistory>();

        public ICollection<RefreshToken> RefreshTokens { get; set; }
            = new List<RefreshToken>();
    }
}