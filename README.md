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

Services:

- API: `http://localhost:5298`
- Web: `http://localhost:5000`
- MySQL: `localhost:3306`

## Vercel frontend deployment

The frontend loads `/app-config.js` before `js/config.js` to initialize `window.API_BASE_URL`.

- In the ASP.NET Web host, `/app-config.js` is generated at runtime from `FrontendSettings:ApiBaseUrl`.
- In static hosting (for example Vercel), `VenueBookingSystem.Web/wwwroot/app-config.js` provides a safe default of `/api`.
- The static file uses a guard and does not overwrite an already-set runtime value.

### Required API routing on Vercel

For Vercel static deployment, `/api/*` must be rewritten to the real backend API host. Do not leave placeholder domains in production config.

Use **Project Settings → Rewrites** and add:

- Source: `/api/:path*`
- Destination: `https://<your-real-api-host>/api/:path*`

Keep `app-config.js` at `/api` unless you intentionally need a direct cross-origin API base URL.
