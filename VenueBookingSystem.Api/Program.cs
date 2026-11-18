using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using VenueBookingSystem.Api.HealthChecks;
using VenueBookingSystem.Api.Services;
using VenueBookingSystem.Application.Common.Settings;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Interfaces.Email;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Application.Security;
using VenueBookingSystem.Application.Services;
using VenueBookingSystem.Infrastructure.Common.Settings;
using VenueBookingSystem.Infrastructure.Data;
using VenueBookingSystem.Infrastructure.Data.Seed;
using VenueBookingSystem.Infrastructure.Email;
using VenueBookingSystem.Infrastructure.Repositories;
using VenueBookingSystem.Infrastructure.Security;
using VenueBookingSystem.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, loggerConfiguration) => loggerConfiguration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// Add services to the container.
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<SsoTokenValidator>();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebFrontend", policy =>
    {
        policy.WithOrigins(
                    "http://localhost:5000",
                    "http://localhost:5300",
                    "http://localhost:5000",
                    "https://localhost:5000",
                    "https://localhost:7300",
                    "http://localhost:5216",
                    "https://localhost:7067")
              .SetIsOriginAllowed(_ => true)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter(policyName: "FixedWindowPolicy", limiterOptions =>
    {
        limiterOptions.PermitLimit = 100;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 10;
    });
});

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition(
        "Bearer",
        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description = "Enter JWT token only. Example: eyJhbGciOiJIUzI1NiIs..."
        });

    options.AddSecurityRequirement(
        new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
});

// Database
var defaultConnStr = builder.Configuration.GetConnectionString("DefaultConnection");
ServerVersion serverVersion;
try
{
    serverVersion = ServerVersion.AutoDetect(defaultConnStr);
}
catch
{
    serverVersion = new MariaDbServerVersion(new Version(10, 4, 32));
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(defaultConnStr, serverVersion, mySqlOptions =>
        mySqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: null)));

// Repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IEmailVerificationTokenRepository, EmailVerificationTokenRepository>();
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
builder.Services.AddScoped<IPasswordResetHistoryRepository, PasswordResetHistoryRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

// Security
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IRefreshTokenService, RefreshTokenService>();

// Application Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmailVerificationService, EmailVerificationService>();
builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
builder.Services.AddScoped<IVenueService, VenueService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<ITimetableService, TimetableService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IDocumentTypeService, DocumentTypeService>();
builder.Services.AddScoped<IVenueAvailabilityCacheService, VenueAvailabilityCacheService>();

// Email
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddHostedService<BookingReminderBackgroundService>();

// Caching & Health Checks
builder.Services.AddMemoryCache();
builder.Services.AddHealthChecks()
    .AddCheck<ApiHealthCheck>("api", tags: new[] { "api", "ready" })
    .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "db", "ready" })
    .AddCheck<CacheHealthCheck>("cache", tags: new[] { "cache", "ready" });

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()
    ?? throw new InvalidOperationException("JwtSettings configuration is missing.");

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
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.SecretKey))
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Console.WriteLine($"[JWT DIAGNOSTIC] OnAuthenticationFailed: {context.Exception.Message}");
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var userIdClaim = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

                if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
                {
                    Console.WriteLine($"[JWT DIAGNOSTIC] Failed: userIdClaim is missing or invalid. Found claims: {string.Join(", ", context.Principal?.Claims.Select(c => $"{c.Type}={c.Value}") ?? Array.Empty<string>())}");
                    context.Fail("Invalid session token.");
                    return;
                }

                var userRepository = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                var user = await userRepository.GetByIdAsync(userId);

                if (user == null || !user.IsActive)
                {
                    Console.WriteLine($"[JWT DIAGNOSTIC] Failed: User null or inactive for ID {userId}");
                    context.Fail("User account is inactive or no longer exists.");
                    return;
                }

                var sessionTicksClaim = context.Principal?.FindFirst(JwtTokenService.SessionTimeClaim)?.Value;
                if (!string.IsNullOrWhiteSpace(sessionTicksClaim) && long.TryParse(sessionTicksClaim, out var sessionTicks) && user.LastLoginAt.HasValue)
                {
                    var tokenTime = new DateTime(sessionTicks, DateTimeKind.Utc);
                    var dbTime = user.LastLoginAt.Value.Kind == DateTimeKind.Unspecified
                        ? DateTime.SpecifyKind(user.LastLoginAt.Value, DateTimeKind.Utc)
                        : user.LastLoginAt.Value.ToUniversalTime();

                    var diffSeconds = Math.Abs((dbTime - tokenTime).TotalSeconds);
                    if (diffSeconds > 120)
                    {
                        Console.WriteLine($"[JWT DIAGNOSTIC] Failed: Session timestamp diff too large ({diffSeconds}s). dbTime={dbTime:o}, tokenTime={tokenTime:o}");
                        context.Fail("Session has been invalidated by a newer login.");
                    }
                }
            }
        };
    });

// Authorization Policies
builder.Services.AddAuthorization(options =>
{
    foreach (var permission in AppPermissions.All)
    {
        options.AddPolicy(permission, policy => policy.RequireClaim(AppPermissions.ClaimType, permission));
    }

    options.AddPolicy("BookingRequester", policy =>
        policy.RequireAssertion(context =>
            context.User.HasClaim(AppPermissions.ClaimType, AppPermissions.Bookings.Manage)));

    options.AddPolicy("AdministratorOnly", policy =>
        policy.RequireAssertion(context =>
            context.User.IsInRole("Administrator") ||
            context.User.IsInRole("JuniorAdmin") ||
            context.User.HasClaim(ClaimTypes.Role, "Administrator") ||
            context.User.HasClaim(ClaimTypes.Role, "JuniorAdmin") ||
            context.User.HasClaim("role", "Administrator") ||
            context.User.HasClaim("role", "JuniorAdmin") ||
            context.User.HasClaim(AppPermissions.ClaimType, AppPermissions.Bookings.ViewStatistics)));

    options.AddPolicy("LecturerOnly", policy =>
        policy.RequireAssertion(context =>
            context.User.IsInRole("Lecturer") ||
            context.User.HasClaim(ClaimTypes.Role, "Lecturer") ||
            context.User.HasClaim("role", "Lecturer")));
});

var app = builder.Build();

app.MapGet("/app-config.js", (IConfiguration configuration) =>
{
    var apiBaseUrl = configuration["FrontendSettings:ApiBaseUrl"] ?? "/api";
    var script = $"window.API_BASE_URL = {JsonSerializer.Serialize(apiBaseUrl.TrimEnd('/'))};";

    return Results.Text(script, "application/javascript");
});

app.Logger.LogInformation(
    "Starting VenueBookingSystem API in {Environment} environment.",
    app.Environment.EnvironmentName);

// Seed database
using (var scope = app.Services.CreateScope())
{
    try
    {
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        await context.Database.MigrateAsync();

        try
        {
            await context.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS `TimetableImportRequests` (
                    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
                    `LecturerId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
                    `LecturerName` longtext CHARACTER SET utf8mb4 NULL,
                    `LecturerEmail` longtext CHARACTER SET utf8mb4 NULL,
                    `RequestType` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
                    `FileName` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
                    `RawDocumentData` longtext CHARACTER SET utf8mb4 NULL,
                    `Status` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
                    `RequestedAt` datetime(6) NOT NULL,
                    `ProcessedAt` datetime(6) NULL,
                    `ProcessedByAdminId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
                    `ProcessedByAdminName` longtext CHARACTER SET utf8mb4 NULL,
                    `AdminNotes` longtext CHARACTER SET utf8mb4 NULL,
                    `ImportedRows` int NOT NULL,
                    `GeneratedBookings` int NOT NULL,
                    PRIMARY KEY (`Id`),
                    KEY `IX_TimetableImportRequests_LecturerId` (`LecturerId`),
                    CONSTRAINT `FK_TimetableImportRequests_Users_LecturerId` FOREIGN KEY (`LecturerId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            ");
        }
        catch (Exception ex)
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            logger.LogWarning(ex, "Note: TimetableImportRequests table creation check handled.");
        }

        await RoleSeeder.SeedAsync(context);
        await UserSeeder.SeedAsync(context, passwordHasher);
        await VenueSeeder.SeedAsync(context);
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while initializing or seeding the database.");
    }
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        var exceptionHandlerPathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
        var ex = exceptionHandlerPathFeature?.Error;
        var message = ex != null ? ex.Message : "An unexpected server error occurred.";

        if (ex != null)
        {
            app.Logger.LogError(ex, "Unhandled exception for {Method} {Path}.", context.Request.Method, context.Request.Path);
        }
        
        var result = System.Text.Json.JsonSerializer.Serialize(new { message = message });
        await context.Response.WriteAsync(result);
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowWebFrontend");

app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RemoteIpAddress", httpContext.Connection.RemoteIpAddress?.ToString());
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.ToString());
    };
});
app.UseRateLimiter();
app.UseResponseCompression();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = HealthReportResponse.WriteCustomHealthReportResponse
});
app.MapHealthChecks("/api/health", new HealthCheckOptions
{
    ResponseWriter = HealthReportResponse.WriteCustomHealthReportResponse
});
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = r => r.Tags.Contains("api")
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = r => r.Tags.Contains("ready")
});

app.MapControllers().RequireRateLimiting("FixedWindowPolicy");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapFallbackToFile("index.html");

app.Run();

/*static DateTime NormalizeUtcTimestamp(DateTime timestamp)
{
    var utc = timestamp.Kind == DateTimeKind.Utc
        ? timestamp
        : timestamp.ToUniversalTime();

    var normalizedTicks = utc.Ticks - (utc.Ticks % 10);
    return new DateTime(normalizedTicks, DateTimeKind.Utc);
}*/
