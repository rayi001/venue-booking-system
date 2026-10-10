# venue-booking-system
AIS Venue Booking System

## Documentation

- Manual API test guide: `docs/manual-api-test-guide.md`
- Email setup guide: `docs/email-setup.md`
- Logging setup guide: `docs/logging-setup.md`
- Docker setup guide: `docker-compose.yml`

## Configuration

Email verification and SMTP settings should be configured in `appsettings.json` / environment-specific appsettings files rather than hard-coded values. This includes Gmail SMTP settings used for testing email verification.

Recommended settings include:
- `EmailSettings:VerificationBaseUrl`
- `EmailSettings:EmailVerifiedRedirectUrl`
- `EmailSettings:EmailVerificationFailedRedirectUrl`
- `EmailSettings:SmtpServer`
- `EmailSettings:SmtpPort`
- `EmailSettings:SenderEmail`
- `EmailSettings:SenderName`
- `EmailSettings:Username`
- `EmailSettings:Password`
- `EmailSettings:EnableSsl`

Use environment-specific configuration or user secrets for sensitive credentials.

## Docker

Build and start the API, Web app, and MySQL:

```sh
docker compose up -d --build
```

Set `MYSQL_ROOT_PASSWORD` before starting Compose.

If you already have a `venue-booking-db-data` volume initialized with a previous MySQL root password, either:

- start Compose once with the existing password and update the database password manually, or
- remove the old volume so MySQL can initialize with the new password.

Services:

- API: `http://localhost:5298`
- Web: `http://localhost:5000`
- MySQL: `localhost:3306`
