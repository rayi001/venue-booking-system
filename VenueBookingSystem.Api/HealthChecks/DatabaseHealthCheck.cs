using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Api.HealthChecks
{
    public class DatabaseHealthCheck : IHealthCheck
    {
        private readonly ApplicationDbContext _context;

        public DatabaseHealthCheck(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                var canConnect = await _context.Database.CanConnectAsync(cancellationToken);
                if (canConnect)
                {
                    return HealthCheckResult.Healthy("MySQL Database is healthy and responsive.", new Dictionary<string, object>
                    {
                        { "database", "vbs01" },
                        { "provider", "MySQL / EF Core" },
                        { "status", "Connected" }
                    });
                }

                return HealthCheckResult.Unhealthy("Unable to connect to MySQL database.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy("MySQL health check failed.", ex);
            }
        }
    }
}
