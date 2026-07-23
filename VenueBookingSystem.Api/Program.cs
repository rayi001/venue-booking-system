var builder = WebApplication.CreateBuilder(args);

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

builder.Services.AddSingleton<VenueBookingSystem.Infrastructure.Repositories.MySqlUserRepository>();
builder.Services.AddSingleton<VenueBookingSystem.Application.Interfaces.Repositories.IUserRepository>(sp =>
    sp.GetRequiredService<VenueBookingSystem.Infrastructure.Repositories.MySqlUserRepository>());

var app = builder.Build();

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
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.Run();
