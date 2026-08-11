using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Caching.Memory;

namespace VenueBookingSystem.Api.HealthChecks
{
    public class CacheHealthCheck : IHealthCheck
    {
        private readonly IMemoryCache _cache;

        public CacheHealthCheck(IMemoryCache cache)
        {
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        }

        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                const string testKey = "health_check_test_key";
                _cache.Set(testKey, "OK", TimeSpan.FromSeconds(5));
                var val = _cache.Get<string>(testKey);

                if (val == "OK")
                {
                    var data = new Dictionary<string, object>
                    {
                        { "cacheProvider", "IMemoryCache" },
                        { "status", "Operational" }
                    };
                    return Task.FromResult(HealthCheckResult.Healthy("Caching service is healthy and operational.", data));
                }

                return Task.FromResult(HealthCheckResult.Unhealthy("Cache read/write test failed."));
            }
            catch (Exception ex)
            {
                return Task.FromResult(HealthCheckResult.Unhealthy($"Cache health check failed: {ex.Message}", ex));
            }
        }
    }
}
