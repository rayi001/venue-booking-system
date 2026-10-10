# Contributing

## Configuration Files

- Keep all JSON configuration files valid and parseable.
- Ensure each `appsettings*.json` file contains a single root JSON object wrapped in `{}`.
- Preserve line endings and formatting consistent with the repository conventions.
- Do not commit environment-specific files such as `appsettings.Development.json` unless the change is intentionally shared.

## Source Control Hygiene

- If a file should remain local only, add it to `.gitignore` and remove it from the index with `git rm --cached` before committing.
- Keep documentation files such as `README.md` under version control unless the team explicitly decides otherwise.

## ASP.NET Core Headers

- When setting response headers, use `Response.Headers["Header-Name"] = value;` or `Append` instead of `Add` to avoid duplicate-key warnings
