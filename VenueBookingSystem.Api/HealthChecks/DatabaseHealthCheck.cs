using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Api.HealthChecks
{
    public class DatabaseHealthCheck : IHealthCheck
    {
        private readonly ApplicationDbContext _dbContext;

        public DatabaseHealthCheck(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
                if (canConnect)
                {
                    var data = new Dictionary<string, object>
                    {
                        { "database", "vbs01" },
                        { "provider", "MySQL / EF Core" },
                        { "status", "Connected" }
                    };

                    return HealthCheckResult.Healthy("MySQL Database is healthy and responsive.", data);
                }

                return HealthCheckResult.Unhealthy("Unable to establish connection to MySQL database.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy($"Database connection failed: {ex.Message}", ex);
            }
        }
    }
}
