# Logging Setup

This solution uses `ILogger<T>` in code and `Serilog` as the logging provider.

## What this gives you

- configurable log levels per environment
- console logs for local debugging
- rolling file logs for troubleshooting
- structured log messages with placeholders
- request logging for API and web requests

## Where to configure it

Edit these files:

- `VenueBookingSystem.Api/appsettings.json`
- `VenueBookingSystem.Api/appsettings.Development.json`
- `VenueBookingSystem.Web/appsettings.json`
- `VenueBookingSystem.Web/appsettings.Development.json`

The main configuration lives in the `Serilog` section, similar to a `log4j.properties` file.

## API log settings

The API writes logs to:

- console
- `Logs/api-.log`

## Web log settings

The web project writes logs to:

- console
- `Logs/web-.log`

## Common configuration keys

### `Serilog:MinimumLevel:Default`
Controls the default minimum log level.

Common values:

- `Verbose`
- `Debug`
- `Information`
- `Warning`
- `Error`
- `Fatal`

### `Serilog:MinimumLevel:Override`
Lets you reduce noisy framework logs.

Recommended overrides:

- `Microsoft`
- `Microsoft.AspNetCore`
- `System`

### `Serilog:WriteTo`
Controls where logs are written.

Current sinks:

- `Console`
- `File`

### `Serilog:Properties:Application`
Adds an application name to each log entry.

## Example changes

To make the API more verbose during troubleshooting, set:

```json
"Serilog": {
  "MinimumLevel": {
    "Default": "Debug"
  }
}
```

To change the file location for API logs:

```json
"Serilog": {
  "WriteTo": [
    {
      "Name": "File",
      "Args": {
        "path": "Logs/custom-api-.log"
      }
    }
  ]
}
```

## How to use it in code

Inject `ILogger<T>` into classes:

```csharp
public class BookingService
{
    private readonly ILogger<BookingService> _logger;

    public BookingService(ILogger<BookingService> logger)
    {
        _logger = logger;
    }
}
```

Then log using placeholders:

```csharp
_logger.LogInformation("Booking created for user {UserId} and venue {VenueId}", userId, venueId);
```

## Troubleshooting tips

- Check the console output while running locally.
- Check the rolling log files under `Logs/`.
- Use `Debug` in development and `Information` or `Warning` in production.
- Keep sensitive values out of log messages.
