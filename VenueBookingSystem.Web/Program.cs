using System;
using System.IO;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Web.Services;
using Serilog;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, loggerConfiguration) => loggerConfiguration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// Ensure WebRootPath exists
var webRootPath = Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
if (!Directory.Exists(webRootPath)) Directory.CreateDirectory(webRootPath);
builder.Environment.WebRootPath = webRootPath;

// Add MVC Controllers with Views
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddHttpContextAccessor();

// Configure HTTP Client for API Integration
var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5298/api/";

builder.Services.AddHttpClient<IVenueService, ApiVenueService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});
builder.Services.AddHttpClient<IBookingService, ApiBookingService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});
builder.Services.AddHttpClient<IUserService, ApiUserService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});
builder.Services.AddHttpClient<IAuditLogService, ApiAuditLogService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});
builder.Services.AddHttpClient<IDocumentTypeService, ApiDocumentTypeService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

// Caching & Performance
builder.Services.AddMemoryCache();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

// JWT Authentication
var jwtSecret = builder.Configuration["JwtSettings:SecretKey"] 
    ?? "SuperSecretDefaultSecurityKeyForJwtTokenGeneration2026!VenueBookingSystem";
var jwtIssuer = builder.Configuration["JwtSettings:Issuer"] ?? "VenueBookingSystemApi";
var jwtAudience = builder.Configuration["JwtSettings:Audience"] ?? "VenueBookingSystemUsers";

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

// Authorization Policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdministratorOnly", policy => policy.RequireRole("Administrator", "JuniorAdmin"));
    options.AddPolicy("LecturerOnly", policy => policy.RequireRole("Lecturer"));
    options.AddPolicy("BookingRequester", policy => policy.RequireRole("Administrator", "Lecturer"));
});

var app = builder.Build();

app.Use(async (context, next) =>
{
    if (context.Request.Path.Equals("/app-config.js", StringComparison.OrdinalIgnoreCase))
    {
        var apiBaseUrl = app.Configuration["FrontendSettings:ApiBaseUrl"] ?? "/api";
        var script = $"window.API_BASE_URL = {JsonSerializer.Serialize(apiBaseUrl.TrimEnd('/'))};";

        context.Response.ContentType = "application/javascript; charset=utf-8";
        await context.Response.WriteAsync(script);
        return;
    }

    await next();
});

app.Logger.LogInformation(
    "Starting VenueBookingSystem Web in {Environment} environment.",
    app.Environment.EnvironmentName);

app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RemoteIpAddress", httpContext.Connection.RemoteIpAddress?.ToString());
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.ToString());
    };
});

app.UseResponseCompression();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

try
{
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "VenueBookingSystem Web terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
