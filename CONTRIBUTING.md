# Contributing

## Configuration Files

- Keep all JSON configuration files valid and parseable.
- Ensure each `appsettings*.json` file contains a single root JSON object wrapped in `{}`.
- Preserve line endings and formatting consistent with the repository conventions.

## ASP.NET Core Headers

- When setting response headers, use `Response.Headers["Header-Name"] = value;` or `Append` instead of `Add` to avoid duplicate-key warnings.
