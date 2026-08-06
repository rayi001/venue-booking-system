# Email Setup

This project uses configurable SMTP settings so development and production can use different mail servers without code changes.

## Configuration

The email settings are read from `EmailSettings` in:

- `VenueBookingSystem.Api/appsettings.json`
- `VenueBookingSystem.Api/appsettings.Development.json`

Supported values:

- `VerificationBaseUrl`
- `PasswordResetBaseUrl`
- `EmailVerifiedRedirectUrl`
- `EmailVerificationFailedRedirectUrl`
- `SmtpServer`
- `SmtpPort`
- `SenderEmail`
- `SenderName`
- `Username`
- `Password`
- `EnableSsl`

## Development Setup

For local testing, use a free SMTP test tool such as:

- `smtp4dev`
- `MailHog`

Recommended local values:

```json
{
  "EmailSettings": {
    "VerificationBaseUrl": "https://localhost:7297/api/emailverification/verify",
    "EmailVerifiedRedirectUrl": "https://localhost:7300/email-verified",
    "EmailVerificationFailedRedirectUrl": "https://localhost:7300/email-verification-failed",
    "PasswordResetBaseUrl": "https://localhost:7300/reset-password",
    "SmtpServer": "localhost",
    "SmtpPort": 2525,
    "SenderEmail": "noreply@venue-booking.test",
    "SenderName": "AIS Venue Booking System",
    "Username": "",
    "Password": "",
    "EnableSsl": false
  }
}
```

## smtp4dev

1. Install or run `smtp4dev` locally.
2. Configure the app to use:
   - `SmtpServer = localhost`
   - `SmtpPort = 2525`
   - `EnableSsl = false`
3. Start the API and register a user.
4. Open the smtp4dev web UI to view the verification email.

## MailHog

1. Run MailHog locally.
2. Configure the app to use the MailHog SMTP port.
3. Register a user or request a password reset.
4. Open the MailHog web UI to inspect the message.

## Production Setup

When development is complete, replace the SMTP values with the organization’s mail server details.

Recommended production practice:

- Keep production settings in `appsettings.Production.json` or environment variables
- Do not store real credentials in source control
- Set the correct public URLs for verification and password reset pages

Example production values:

```json
{
  "EmailSettings": {
    "VerificationBaseUrl": "https://api.your-org.com/api/emailverification/verify",
    "EmailVerifiedRedirectUrl": "https://web.your-org.com/email-verified",
    "EmailVerificationFailedRedirectUrl": "https://web.your-org.com/email-verification-failed",
    "PasswordResetBaseUrl": "https://web.your-org.com/reset-password",
    "SmtpServer": "smtp.your-org.com",
    "SmtpPort": 587,
    "SenderEmail": "noreply@your-org.com",
    "SenderName": "Venue Booking System",
    "Username": "smtp-user",
    "Password": "smtp-password",
    "EnableSsl": true
  }
}
```

## Flow Summary

- User registers
- Verification token is created
- Email is sent through SMTP
- User clicks verification link
- API validates token and marks the account as verified

## Notes

- If SMTP is not configured, the current implementation logs the email instead of breaking the app.
- Android clients only consume the API and do not need SMTP settings.
