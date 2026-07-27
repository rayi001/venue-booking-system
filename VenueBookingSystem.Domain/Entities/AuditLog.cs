using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace VenueBookingSystem.Domain.Entities
{
    public class AuditLog
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid? UserId { get; set; }
        public User? User { get; set; }

        public string Action { get; set; } = string.Empty;

        public string? EntityName { get; set; }

        public Guid? EntityId { get; set; }

        public string? IpAddress { get; set; }

        public string? Details { get; set; }

        [Column("Timestamp")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}