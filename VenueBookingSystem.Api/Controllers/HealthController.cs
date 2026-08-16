using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous]
    public class HealthController : ControllerBase
    {
        private readonly HealthCheckService _healthCheckService;

        public HealthController(HealthCheckService healthCheckService)
        {
            _healthCheckService = healthCheckService;
        }

        /// <summary>
        /// System Health Check Endpoint (DevOps Monitoring)
        /// Checks status of API, MySQL Database connectivity, and Caching service.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetHealthStatus()
        {
            var report = await _healthCheckService.CheckHealthAsync();
            var response = new
            {
                status = report.Status.ToString(),
                timestamp = DateTime.UtcNow.ToString("o"),
                totalDurationMs = report.TotalDuration.TotalMilliseconds,
                services = report.Entries.ToDictionary(
                    e => e.Key,
                    e => new
                    {
                        status = e.Value.Status.ToString(),
                        description = e.Value.Description,
                        durationMs = e.Value.Duration.TotalMilliseconds,
                        data = e.Value.Data
                    })
            };

            return report.Status == HealthStatus.Healthy
                ? Ok(response)
                : StatusCode(503, response);
        }
    }
}
