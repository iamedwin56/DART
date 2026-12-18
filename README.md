# Dallas Historical Weather Exercise

This solution contains a C# ASP.NET Core API and an Angular UI. The API reads dates from `dates.txt`, validates and normalizes them, fetches daily Dallas weather from Open-Meteo, caches successful results as JSON, and exposes the combined result through `/api/weather`.

## Prerequisites

- .NET 11 SDK
- Node.js 24.15 or later (or 22.22.3 or later)
- npm
- Angular CLI (optional; `npm start` can use the local CLI)

## Run the backend

From the repository root:

```powers
dotnet restore WeatherExercise.slnx
dotnet run --project Weather.Api/Weather.Api.csproj --launch-profile http
```

The API will be available at `http://localhost:5125`. Swagger is available at `/swagger`. The HTTP launch profile matches the Angular development server; HTTPS redirection remains enabled outside Development.

The backend can be run directly from Visual Studio by opening `WeatherExercise.slnx` and starting `Weather.Api`.

## Run the UI

In a separate terminal:

```powers
cd weather-ui
npm install
npm start
```

Open `http://localhost:4200`.

## Project layout

- `dates.txt` - input dates
- `Weather.Api/` - ASP.NET Core backend
- `weather-data/` - cached JSON responses
- `weather-ui/` - Angular frontend
- `AI_NOTES.md` - AI assistance notes

## Assumptions

- Dallas is represented by latitude `32.78` and longitude `-96.8`.
- Open-Meteo values are reported in degrees Celsius and millimeters.
- Invalid input dates are included in the API response with an error rather than stopping the whole request.
- Successful API responses are cached by date. A failed or empty API result is not cached, allowing a later request to retry.
