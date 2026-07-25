using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Interfaces.Repositories;
using VenueBookingSystem.Application.Interfaces.Security;
using VenueBookingSystem.Application.Services;
using VenueBookingSystem.Infrastructure.Data;
using VenueBookingSystem.Infrastructure.Data.Seed;
using VenueBookingSystem.Infrastructure.Repositories;
using VenueBookingSystem.Infrastructure.Security;
using VenueBookingSystem.Application.Interfaces.Email;
using VenueBookingSystem.Infrastructure.Email;
using VenueBookingSystem.Application.Common.Settings;
using VenueBookingSystem.Infrastructure.Common.Settings;

var builder = WebApplication.CreateBuilder(args);

<<<<<<< HEAD
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<VenueBookingSystem.Application.Interfaces.Security.IPasswordHasher, VenueBookingSystem.Infrastructure.Security.PasswordHasher>();
builder.Services.AddScoped<VenueBookingSystem.Application.Interfaces.IAuthService, VenueBookingSystem.Application.Services.AuthService>();
=======
// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddHttpContextAccessor();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowLocalFrontend",
        policy =>
        {
            policy
                .WithOrigins(
                    "http://localhost:5298",
                    "https://localhost:7297")
                .AllowAnyHeader()
                .AllowAnyMethod();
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
            Description =
                "Enter JWT token only. Example: eyJhbGciOiJIUzI1NiIs..."
        });

    options.AddSecurityRequirement(
        new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference =
                        new Microsoft.OpenApi.Models.OpenApiReference
                        {
                            Type =
                                Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                },
                Array.Empty<string>()
            }
        });
});

// Database

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.AutoDetect(
            builder.Configuration.GetConnectionString("DefaultConnection"))));

// Repositories

builder.Services.AddScoped<IUserRepository, UserRepository>();

builder.Services.AddScoped<IRoleRepository, RoleRepository>();

builder.Services.AddScoped<
    IEmailVerificationTokenRepository,
    EmailVerificationTokenRepository>();

builder.Services.AddScoped<
    IPasswordResetTokenRepository,
    PasswordResetTokenRepository>();

builder.Services.AddScoped<
    IPasswordResetHistoryRepository,
    PasswordResetHistoryRepository>();

builder.Services.AddScoped<
    IRefreshTokenRepository,
    RefreshTokenRepository>();

// Security

builder.Services.AddSingleton<
    IPasswordHasher,
    PasswordHasher>();

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

builder.Services.AddScoped<
    IJwtTokenService,
    JwtTokenService>();

builder.Services.AddScoped<
    IRefreshTokenService,
    RefreshTokenService>();

// Application Services

builder.Services.AddScoped<
    IAuthService,
    AuthService>();

builder.Services.AddScoped<
    IEmailVerificationService,
    EmailVerificationService>();

builder.Services.AddScoped<
    IPasswordResetService,
    PasswordResetService>();

// Email

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

builder.Services.AddScoped<
    IEmailService,
    EmailService>();

builder.Services.AddScoped<
    IUserService,
    UserService>();

// JWT Authentication

var jwtSettings =
    builder.Configuration
        .GetSection("JwtSettings")
        .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "JwtSettings configuration is missing.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,

                ValidateAudience = true,

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,

                ValidIssuer =
                    jwtSettings.Issuer,

                ValidAudience =
                    jwtSettings.Audience,

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            jwtSettings.SecretKey))
            };
    });

// Authorization Policies

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        "AdministratorOnly",
        policy => policy.RequireRole("Administrator"));

    options.AddPolicy(
        "LecturerOnly",
        policy => policy.RequireRole("Lecturer"));

    options.AddPolicy(
        "StudentOnly",
        policy => policy.RequireRole("Student"));

    options.AddPolicy(
        "BookingRequester",
        policy => policy.RequireRole(
            "Student",
            "Lecturer"));
});
>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431

builder.Services.AddSingleton<VenueBookingSystem.Infrastructure.Repositories.MySqlUserRepository>();
builder.Services.AddSingleton<VenueBookingSystem.Application.Interfaces.Repositories.IUserRepository>(sp =>
    sp.GetRequiredService<VenueBookingSystem.Infrastructure.Repositories.MySqlUserRepository>());

var app = builder.Build();

<<<<<<< HEAD
using (var scope = app.Services.CreateScope())
{
    try
    {
        var repository = scope.ServiceProvider.GetRequiredService<VenueBookingSystem.Infrastructure.Repositories.MySqlUserRepository>();
        await repository.InitializeAsync();
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while initializing the MySQL database.");
    }
=======
// Seed database

using (var scope = app.Services.CreateScope())
{
    var context =
        scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

    await RoleSeeder.SeedAsync(context);
>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI();
}

<<<<<<< HEAD
app.UseCors("AllowAll");
app.UseDefaultFiles();
app.UseStaticFiles();
=======
app.UseHttpsRedirection();

app.UseCors("AllowLocalFrontend");

// Authentication / Authorization

app.UseAuthentication();

app.UseAuthorization();

>>>>>>> b1ea7eaaf5189856a50a29653c4d938ae2579431
app.MapControllers();

app.Run();