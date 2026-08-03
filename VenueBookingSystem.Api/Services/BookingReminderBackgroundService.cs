using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VenueBookingSystem.Application.Interfaces;

namespace VenueBookingSystem.Api.Services
{
    public class BookingReminderBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<BookingReminderBackgroundService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(15);

        public BookingReminderBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<BookingReminderBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Booking Reminder Background Service started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                        int remindersSent = await bookingService.SendUpcomingBookingRemindersAsync();
                        
                        if (remindersSent > 0)
                        {
                            _logger.LogInformation("Automated 24-Hour Reminder Service sent {Count} booking reminder email(s).", remindersSent);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred while executing Booking Reminder Background Service.");
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }

            _logger.LogInformation("Booking Reminder Background Service stopped.");
        }
    }
}
