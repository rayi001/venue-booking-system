# venue-booking-system
AIS Venue Booking System

## Documentation

- Manual API test guide: `docs/manual-api-test-guide.md`
- Email setup guide: `docs/email-setup.md`
- Logging setup guide: `docs/logging-setup.md`
- Docker setup guide: `docker-compose.yml`

## Repository Structure and Deployment Targets

- `VenueBookingSystem.Api` (`net8.0` ASP.NET Core): backend API + DB access.
- `VenueBookingSystem.Web` (`net8.0` ASP.NET Core): server-rendered web host.
- `VenueBookingSystem.Web/wwwroot`: static frontend assets (`index.html`, `dashboard.html`, `login.html`, `register.html`, JS/CSS).

### Deployable on Vercel

This repository includes ASP.NET Core API/backend services that are **not** deployed as a native long-running ASP.NET server on Vercel.

For Vercel deployment, use the static frontend in:

- `VenueBookingSystem.Web/wwwroot`

Host the backend API separately (for example Azure App Service, Render, Fly.io, VM, Docker host, etc.).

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

## Build/Run Commands in This Repository

- API run (local): `dotnet run --project VenueBookingSystem.Api`
- Web host run (local): `dotnet run --project VenueBookingSystem.Web`
- Build solution: `dotnet build VenueBookingSystem.sln`
- Tests: `dotnet test VenueBookingSystem.Tests/VenueBookingSystem.Tests.csproj`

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

## Vercel Deployment (Frontend Only)

### 1) Create/select Vercel project

1. Import this GitHub repository in Vercel.
2. Set **Root Directory** to:
   - `VenueBookingSystem.Web/wwwroot`
3. Framework preset:
   - `Other`
4. Build command:
   - leave empty
5. Output directory:
   - leave empty (the root directory itself is static output)

### 2) Configure API rewrite

The frontend calls `/api/...`. A Vercel rewrite is provided in:

- `VenueBookingSystem.Web/wwwroot/vercel.json`

Before production deploy, update this placeholder destination:

```json
"destination": "https://your-api-hostname.example.com/api/:path*"
```

Replace `your-api-hostname.example.com` with your real deployed backend host.

### 3) Required backend environment variables (not on Vercel frontend)

Set these on the backend host (API deployment), not in the static frontend:

- `ConnectionStrings__DefaultConnection`
- `JwtSettings__SecretKey`
- SMTP/email settings under `EmailSettings__*` (for example username/password)
- Any other secrets currently read from API `appsettings.*.json`

### 4) Limitations

- Vercel deployment here serves **frontend static assets only**.
- The ASP.NET Core API, DB migrations/seeding, background services, uploads (`wwwroot/uploads`), and server-side authentication logic must run on your backend host.
- If backend CORS is locked down in your environment, allow your Vercel frontend domain there.
