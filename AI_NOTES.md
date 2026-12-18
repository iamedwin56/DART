# AI Notes

## AI tools used

- GitHub Copilot / Copilot SDK in VS Code

## Helpful prompts

1. “Create an ASP.NET Core weather service that parses the supplied date formats, calls Open-Meteo, handles failures, and caches successful JSON responses.”
2. “Build a standalone Angular table UI with loading, error, sorting, and row-detail states.”
3. “Create README and run instructions for a .NET/Angular solution on Windows.”

## Concrete correction

The initial caching approach stored API error responses. I detected this as a practical problem because a temporary network or API failure could prevent retries until the file was manually removed. I corrected the service to write only successful weather responses and to return transient failures in memory.

## Code written or reviewed manually

- I manually reviewed and adjusted date-format validation, especially requiring exact `MM/dd/yyyy`, `MMMM d, yyyy`, and `MMM-d-yyyy` formats rather than permissive parsing.
- I manually confirmed the Dallas coordinates and output units.
- I manually chose to avoid caching network failures so they remain retryable.
