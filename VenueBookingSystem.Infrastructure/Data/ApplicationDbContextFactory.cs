using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace VenueBookingSystem.Infrastructure.Data
{
    public class ApplicationDbContextFactory
        : IDesignTimeDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext(string[] args)
        {
            var basePath = Directory.GetParent(
                    Directory.GetCurrentDirectory())
                ?.FullName;


            var configuration = new ConfigurationBuilder()
                .SetBasePath(basePath!)
                .AddJsonFile(
                    "VenueBookingSystem.Api/appsettings.json",
                    optional: false)
                .Build();


            var connectionString =
                configuration.GetConnectionString(
                    "DefaultConnection");


            var optionsBuilder =
                new DbContextOptionsBuilder<ApplicationDbContext>();


            optionsBuilder.UseMySql(
                connectionString,
                ServerVersion.AutoDetect(connectionString));


            return new ApplicationDbContext(
                optionsBuilder.Options);
        }
    }
}