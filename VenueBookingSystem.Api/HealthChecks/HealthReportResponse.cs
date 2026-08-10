using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Text.Json;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace VenueBookingSystem.Api.HealthChecks
{
    public static class HealthReportResponse
    {
        public static async Task WriteCustomHealthReportResponse(HttpContext context, HealthReport report)
        {
            context.Response.ContentType = "application/json";
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public static Task WriteCustomHealthReportResponse(HttpContext context, HealthReport report)
        {
            context.Response.ContentType = "application/json; charset=utf-8";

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

            await context.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions { WriteIndented = true }));
                timestamp = DateTime.UtcNow,
                totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
                services = report.Entries.ToDictionary(
                    entry => entry.Key,
                    entry => new
                    {
                        status = entry.Value.Status.ToString(),
                        description = entry.Value.Description,
                        durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 2),
                        data = entry.Value.Data,
                        error = entry.Value.Exception?.Message
                    })
            };

            return context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
        }
    }
}
