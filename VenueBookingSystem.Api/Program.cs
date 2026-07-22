var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<VenueBookingSystem.Application.Interfaces.Repositories.IUserRepository, VenueBookingSystem.Infrastructure.Repositories.InMemoryUserRepository>();
builder.Services.AddSingleton<VenueBookingSystem.Application.Interfaces.Security.IPasswordHasher, VenueBookingSystem.Infrastructure.Security.PasswordHasher>();
builder.Services.AddScoped<VenueBookingSystem.Application.Interfaces.IAuthService, VenueBookingSystem.Application.Services.AuthService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.Run();
