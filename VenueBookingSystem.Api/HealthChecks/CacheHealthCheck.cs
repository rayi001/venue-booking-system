using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace VenueBookingSystem.Api.HealthChecks
{
    public class CacheHealthCheck : IHealthCheck
    {
        private readonly IMemoryCache _cache;

        public CacheHealthCheck(IMemoryCache cache)
        {
            _cache = cache;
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
                    return Task.FromResult(HealthCheckResult.Healthy("Caching service is healthy and operational.", new Dictionary<string, object>
                    {
                        { "cacheProvider", "IMemoryCache" },
                        { "status", "Operational" }
                    }));
                }

                return Task.FromResult(HealthCheckResult.Unhealthy("Cache read/write test failed."));
            }
            catch (Exception ex)
            {
                return Task.FromResult(HealthCheckResult.Unhealthy("Cache health check failed.", ex));
        private readonly IMemoryCache _memoryCache;

        public CacheHealthCheck(IMemoryCache memoryCache)
        {
            _memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache));
        }

        public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                const string testKey = "__health_check_test_key__";
                var testVal = DateTime.UtcNow.Ticks.ToString();

                _memoryCache.Set(testKey, testVal, TimeSpan.FromSeconds(10));
                
                if (_memoryCache.TryGetValue(testKey, out string? cachedVal) && cachedVal == testVal)
                {
                    _memoryCache.Remove(testKey);

                    var data = new Dictionary<string, object>
                    {
                        { "cacheProvider", "IMemoryCache" },
                        { "status", "Operational" }
                    };

                    return Task.FromResult(HealthCheckResult.Healthy("Caching service is healthy and operational.", data));
                }

                return Task.FromResult(HealthCheckResult.Degraded("Cache read/write test failed verification."));
            }
            catch (Exception ex)
            {
                return Task.FromResult(HealthCheckResult.Unhealthy($"Caching service error: {ex.Message}", ex));
            }
        }
    }
}
