using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface IAuditLogService
    {
        Task LogAsync(Guid? userId, string action, string ipAddress, string details);
        Task<List<AuditLogDto>> GetLogsAsync(int limit = 100);
    }
}
