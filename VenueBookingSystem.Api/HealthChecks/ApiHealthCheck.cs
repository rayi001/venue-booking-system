using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace VenueBookingSystem.Api.HealthChecks
{
    public class ApiHealthCheck : IHealthCheck
    {
        private static readonly DateTime StartTime = DateTime.UtcNow;

        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            var process = Process.GetCurrentProcess();
            var uptime = DateTime.UtcNow - StartTime;
            var memoryMb = Math.Round(process.WorkingSet64 / (1024.0 * 1024.0), 2);

            var data = new Dictionary<string, object>
            {
                { "apiName", "VenueBookingSystem.Api" },
                { "environment", Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production" },
                { "processId", process.Id },
                { "uptime", uptime.ToString(@"dd\.hh\:mm\:ss") },
                { "workingSetMemoryMb", memoryMb },
                { "dotnetVersion", Environment.Version.ToString() }
            };

            return Task.FromResult(HealthCheckResult.Healthy("API service is healthy and online.", data));
        public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var process = Process.GetCurrentProcess();
                var uptime = DateTime.UtcNow - StartTime;
                var memoryMb = Math.Round(process.WorkingSet64 / (1024.0 * 1024.0), 2);

                var data = new Dictionary<string, object>
                {
                    { "apiName", "VenueBookingSystem.Api" },
                    { "environment", Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production" },
                    { "processId", process.Id },
                    { "uptime", uptime.ToString(@"dd\.hh\:mm\:ss") },
                    { "workingSetMemoryMb", memoryMb },
                    { "dotnetVersion", Environment.Version.ToString() }
                };

                return Task.FromResult(HealthCheckResult.Healthy("API service is healthy and online.", data));
            }
            catch (Exception ex)
            {
                return Task.FromResult(HealthCheckResult.Unhealthy($"API Health Check failed: {ex.Message}", ex));
            }
        }
    }
}
